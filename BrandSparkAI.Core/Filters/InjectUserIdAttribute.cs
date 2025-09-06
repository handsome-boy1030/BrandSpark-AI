using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using MyAiChatApp.Common.constant;

namespace MyAiChatApp.Core.Filters 
{
    /// <summary>
    /// 一个 Action Filter，用于自动从 JWT Token 中解析用户ID，
    /// 并将其注入到 Action 方法的参数中。
    /// </summary>
    [AttributeUsage(AttributeTargets.Method, AllowMultiple = false, Inherited = true)]
    public class InjectUserIdAttribute : ActionFilterAttribute
    {
        private readonly string _parameterName;

        /// <summary>
        /// 构造函数。
        /// </summary>
        /// <param name="parameterName">Action 方法中接收用户ID的参数名，默认为 "userId"。</param>
        public InjectUserIdAttribute(string parameterName = MessageConstant.UserId)
        {
            _parameterName = parameterName;
        }

        /// <summary>
        /// 在 Action 方法执行之前被调用。这是我们实现注入逻辑的地方。
        /// </summary>
        /// <param name="context">包含有关当前请求和 Action 的上下文信息。</param>
        public override void OnActionExecuting(ActionExecutingContext context)
        {
            // 首先，检查目标 Action 方法是否真的定义了我们期望注入的参数。
            // 这是一个好习惯，可以避免不必要的处理和潜在的错误。
            if (!context.ActionDescriptor.Parameters.Any(p => p.Name == _parameterName))
            {
                // 如果没有这个参数，过滤器就不做任何事情，直接调用基类方法。
                base.OnActionExecuting(context);
                return;
            }

            // 从 HttpContext.User 中获取声明。
            // User 属性是由 ASP.NET Core 的认证中间件填充的。
            var user = context.HttpContext.User;

            // 检查用户是否已认证。
            if (user?.Identity?.IsAuthenticated != true)
            {
                // 如果未认证，直接中断请求并返回 401 Unauthorized。
                context.Result = new UnauthorizedObjectResult(new { message = MessageConstant.Unauthorized });
                return; // 阻止 Action 继续执行
            }

            // 查找名为 NameIdentifier 的声明，它通常用于存放用户唯一ID。
            var userIdString = user.FindFirstValue(ClaimTypes.NameIdentifier);

            // 尝试将字符串形式的ID解析为 long 类型。
            if (long.TryParse(userIdString, out var userId))
            {
                // 解析成功！将 long 类型的 userId 存入 ActionArguments 字典。
                // 字典的 key 必须与 Action 方法的参数名完全匹配。
                context.ActionArguments[_parameterName] = userId;
            }
            else
            {
                // 如果声明存在但无法解析为 long，说明 Token 有问题。
                // 中断请求并返回 401 Unauthorized。
                context.Result = new UnauthorizedObjectResult(new { message = MessageConstant.Unauthorized });
                return; // 阻止 Action 继续执行
            }

            // 所有检查都通过了，调用基类方法以允许 Action 正常执行。
            base.OnActionExecuting(context);
        }
    }
}