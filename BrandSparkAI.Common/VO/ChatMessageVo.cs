namespace MyAiChatApp.Common.VO;

/**
 * 查询聊天记录
 */
public class ChatMessageVo
{
    /// <summary>
    /// 角色 ("user" 或 "assistant")
    /// </summary>
    public string? Role { get; set; }

    /// <summary>
    /// 消息内容
    /// </summary>
    public string? Content { get; set; }

    /// <summary>
    /// 消息发送的时间戳 (可以格式化为字符串)
    /// 例如： "2023-10-27 10:30:00"
    /// </summary>
    public string? CreateTime { get; set; }
    // --- 新增一个图片列表属性 ---
    public List<ImageVo>? Images { get; set; } 
}