namespace MyAiChatApp.Common.VO;

public class KnowledgeArticleDetailVo: KnowledgeArticleVo
{
    public string FileName { get; set; }
    public string PreviewUrl { get; set; } // 用于前端预览的URL
    public string Content { get; set; } = string.Empty; 
    public string? HtmlContent { get; set; } // HTML 内容
}