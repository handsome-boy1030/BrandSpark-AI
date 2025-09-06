using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MyAiChatApp.Common.constant;
using MyAiChatApp.Common.Dto;
using MyAiChatApp.Common.Dto.ChatMessages;
using MyAiChatApp.Common.utils;
using MyAiChatApp.Core.Filters;
using MyAiChatApp.Core.Services;
using MyAiChatApp.Core.Services.IServices;

namespace MyAiChatApp.Backend.Controllers;
/**
 * AI 问答
 */
[ApiController]
[Route("/chat")]
[Authorize]
public class ChatController(IChatService chatService, ILogger<ChatController> logger) : ControllerBase
{
    /**
     * 流式
     */
    [InjectUserId]
    [HttpPost("stream")]
    public async Task PostMessageStream([FromBody] ChatDto? chatDto, long userId,
        CancellationToken cancellationToken)
    {
        // 设置响应头为纯文本事件流
        Response.Headers.Append("Content-Type", "text/plain; charset=utf-8");
        Response.Headers.Append("Cache-Control", "no-cache");
        Response.Headers.Append("Connection", "keep-alive");

        if (chatDto?.Messages == null || !chatDto.Messages.Any())
        {
            logger.LogInformation($"前端发送过来的聊天记录{chatDto?.Messages}");
            await Response.WriteAsync(MessageConstant.RequestContentCannotBeEmpty, cancellationToken);
            return;
        }

        try
        {
            // 获取服务层的流
            var stream = chatService.GetAiReplyStreamAsync(chatDto, userId, cancellationToken);
            // 手动遍历流，并将每个块直接写入响应体
            await foreach (var chunk in stream.WithCancellation(cancellationToken))
            {
                await Response.WriteAsync(chunk, cancellationToken);
                // 每次写入后立即刷新，确保数据能实时发送到客户端
                await Response.Body.FlushAsync(cancellationToken);
            }
        }
        catch (OperationCanceledException)
        {
            // 客户端断开连接，是正常情况
            logger.LogInformation("客户端断开连接");
        }
        catch (Exception ex)
        {
            logger.LogInformation($"[流式错误] {ex.Message}");
            // 在流中发送错误信息
            await Response.WriteAsync("Error: 处理您的请求时发生了一个内部错误。", cancellationToken);
        }
    }

    /**
    * 查询历史记录
    */
    [HttpGet("history/{sessionId}")]
    [InjectUserId]
    public async Task<IActionResult> GetHistory(long sessionId, long userId)
    {
        var historyVos = await chatService.GetHistoryAsync(sessionId, userId);
        return Ok(AjaxResult.Success(historyVos));
    }

    /**
     * 对话列表
     */
    [HttpGet("sessions")]
    [InjectUserId]
    public async Task<IActionResult> GetChatSessionsAsync(long userId)
    {
        logger.LogInformation($"查询用户 {userId} 的聊天会话列表");
        var chatSessions = await chatService.GetChatSessionsAsync(userId);
        return Ok(AjaxResult.Success(chatSessions));
    }

    /**
     * 删除对话
     */
    [HttpDelete("sessions/{sessionId}")]
    [InjectUserId]
    public async Task<IActionResult> DeleteSession(long sessionId,long userId)
    {
        var deleteSessionAsync = await chatService.DeleteSessionAsync(sessionId, userId);
        if (deleteSessionAsync)
        {
            return Ok(AjaxResult.Success());
        }
        return Ok(AjaxResult.Error("删除失败"));
    }

    /**
     * 修改对话标题
     */
    [HttpPut("sessions/{sessionId}")]
    [InjectUserId]
    public async Task<IActionResult> UpdateSessions(long sessionId,long userId,[FromBody] UpdateSessionDto? updateSessionDto)
    {
        var updateSessionTitleAsync = await chatService.UpdateSessionTitleAsync(updateSessionDto, sessionId, userId);
        if (updateSessionTitleAsync)
        {
            return Ok(AjaxResult.Success());
        }
        return Ok(AjaxResult.Error("修改失败"));
    }
}