using MyAiChatApp.Common.Dto;
using MyAiChatApp.Common.Dto.ChatMessages;
using MyAiChatApp.Common.Request;

// 确保引用了 MessageDto
namespace MyAiChatApp.Core.Services;

public interface ITokenizer
{
    // 计算单个 MessageDto 的 Token 数量
    int CountTokens(ChatMessageDto chatMessage);

    // 计算 MessageDto 列表的总 Token 数量
    int CountTokens(List<ChatMessageDto> messages);
    
    // 计算纯字符串的 Token 数量
    int CountTokens(string text);
}