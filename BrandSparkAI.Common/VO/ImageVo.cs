namespace MyAiChatApp.Common.VO;

public class ImageVo
{
    public long Id { get; set; }
    public string? FileName { get; set; } = string.Empty;
    public string UpdateTime { get; set; } = string.Empty; // 格式化为字符串
    public long FileSize { get; set; }
    public string Type { get; set; } = "image";
    public string? Url { get; set; } 
}