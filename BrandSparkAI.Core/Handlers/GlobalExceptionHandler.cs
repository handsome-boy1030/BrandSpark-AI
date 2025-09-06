using System.Net;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using MyAiChatApp.Common.constant;
using MyAiChatApp.Common.Exceptions;
using MyAiChatApp.Common.utils;

namespace MyAiChatApp.Core.Handlers;

//全局异常
public class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception,
        CancellationToken cancellationToken)
    {
        // 记录异常信息
        logger.LogError(exception, "异常信息：{ErrorMessage}", exception.Message);
        // 根据异常类型设置不同的响应
        var (statusCode, errorResult) = exception switch
        {
            UserNotFoundException ex => (HttpStatusCode.BadRequest, AjaxResult.Error(CodeConstant.BadRequest,ex.Message)),
            InvalidPasswordException ex => (HttpStatusCode.BadRequest, AjaxResult.Error(CodeConstant.BadRequest, ex.Message)),
            // 其他所有未处理的异常
            _ => (HttpStatusCode.InternalServerError, AjaxResult.Error(CodeConstant.InternalServerError, MessageConstant.UnknownError))
        };
        // 设置HTTP响应状态码
        httpContext.Response.StatusCode = (int)statusCode;

        // 设置响应内容为JSON
        httpContext.Response.ContentType = "application/json";

        // 将 AjaxResult 对象序列化为 JSON 并写入响应体
        await httpContext.Response.WriteAsJsonAsync(errorResult, cancellationToken);

        // 返回 true 表示异常已经被处理，ASP.NET Core 不会再继续处理它
        return true;
    }
}