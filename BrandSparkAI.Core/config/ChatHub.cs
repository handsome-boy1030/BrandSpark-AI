using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

//它处理客户端和服务器之间的通信。
namespace MyAiChatApp.Core.config
{
    // [Authorize] 确保只有登录的用户才能连接到这个 Hub
    [Authorize]
    public class ChatHub : Hub
    {
        // 当一个新客户端连接时会被调用
        public override async Task OnConnectedAsync()
        {
            // 从HttpContext中获取用户ID
            var userId = Context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!string.IsNullOrEmpty(userId))
            {
                // 将当前连接添加到一个以用户ID命名的组里
                // 这样我们就可以只给这个特定用户发送消息
                await Groups.AddToGroupAsync(Context.ConnectionId, $"user_{userId}");
                Console.WriteLine($"[SignalR] 用户 {userId} 已连接, ConnectionId: {Context.ConnectionId}");
            }
            else
            {
                Console.WriteLine(
                    $"[SignalR 警告] OnConnectedAsync: 无法从 Token 中获取到 UserId！认证失败或 Claim 缺失。连接 {Context.ConnectionId} 未能加入任何用户组。");
            }

            await base.OnConnectedAsync();
        }

        // 当客户端断开连接时会被调用
        public override async Task OnDisconnectedAsync(Exception? exception)
        {
            var userId = Context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!string.IsNullOrEmpty(userId))
            {
                await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"user_{userId}");
                Console.WriteLine($"[SignalR] 用户 {userId} 已断开连接, ConnectionId: {Context.ConnectionId}");
            }

            await base.OnDisconnectedAsync(exception);
        }
    }
}