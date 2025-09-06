namespace MyAiChatApp.Common.Dto;

/**
 * 用于在消息中传递图片信息
 */
public class ImageDto
{
    public long Id { get; set; }
    public string? Url { get; set; } // 图片的URL或Base64字符串
}