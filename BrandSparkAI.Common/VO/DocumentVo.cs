namespace MyAiChatApp.Common.VO;

public class DocumentVo
{
    public long Id { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string UpdateTime { get; set; } = string.Empty;
    public long FileSize { get; set; }
    public string Type { get; set; } = "document";

}