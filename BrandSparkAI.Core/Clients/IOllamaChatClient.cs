using MyAiChatApp.Common.Dto.ChatMessages;

namespace MyAiChatApp.Core.Clients;

public interface IOllamaChatClient
{
    /// 以流式方式获取 Ollama 模型的回复。
    /// <param name="modelName">要使用的具体模型名称 (例如 "qwen2:1.5b" 或 "llava-phi3")</param>
    /// <param name="messages">发送给模型的完整消息上下文</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>一个异步的字符串流，每个字符串是回复的一个片段</returns>
    IAsyncEnumerable<string> GetReplyStreamAsync(
        string modelName,
        List<ChatMessageDto> messages,
        CancellationToken cancellationToken);
    
    /// <summary>
    /// 异步总结给定的文本内容。
    /// </summary>
    /// <param name="textToSummarize">需要总结的文本。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>总结后的文本内容。</returns>
    Task<string> SummarizeTextAsync(string textToSummarize, CancellationToken cancellationToken);
}