using MyAiChatApp.Common.Dto;
using SharpToken;
using System.Linq;
using MyAiChatApp.Common.Dto.ChatMessages;
using MyAiChatApp.Common.Request;

namespace MyAiChatApp.Core.Services.IServices;

/// <summary>
/// 基于 SharpToken 实现的 Token 计算器。
/// 适用于兼容 OpenAI 或 DeepSeek (cl100k_base) Tokenizer 的模型。
/// </summary>
public class SharpTokenizer : ITokenizer
{
    // DeepSeek V2 目前据称兼容 cl100k_base，所以这里选用此编码。
    // 如果你的模型有其他推荐的编码，请在这里更改。
    private readonly GptEncoding _encoding = GptEncoding.GetEncoding("cl100k_base");

    // 计算单个 MessageDto 的 Token 数量
    public int CountTokens(ChatMessageDto chatMessage)
    {
        if (chatMessage == null)
        {
            return 0;
        }

        // 1. 计算消息内容（Content）的 Token 数量。
        //    使用 ?? "" 来处理 Content 为 null 的情况。
        var contentTokens = _encoding.Encode(chatMessage.Content ?? "").Count;

        // 2. 加上每条消息的固定结构开销。
        //    对于 OpenAI 模型，每条消息都有大约 4 个 Token 的开销，
        //    用于表示角色（user/assistant/system）和消息之间的分隔符。
        //    例如：<|im_start|>system\n{message}<|im_end|>\n
        const int overheadPerMessage = 4;

        return contentTokens + overheadPerMessage;
    }
    
    // 计算 MessageDto 列表的总 Token 数量
    public int CountTokens(List<ChatMessageDto> messages)
    {
        if (messages == null || messages.Count == 0)
        {
            return 0;
        }

        // 使用 LINQ 的 Sum 方法，对列表中的每条消息调用 CountTokens 方法并求和。
        // 这样可以重用单条消息的计算逻辑，使代码更清晰。
        var totalTokens = messages.Sum(CountTokens);

        // 在所有消息的末尾，还需要为即将生成的AI回复添加一个起始提示。
        // 例如，一个 <|im_start|>assistant<|im_end|> 结构，这会增加约 2-3 个 Token。
        const int replyStartOverhead = 2;
        
        return totalTokens + replyStartOverhead;
    }
    
    // 计算纯字符串的 Token 数量
    public int CountTokens(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return 0;
        }
        return _encoding.Encode(text).Count;
    }
}