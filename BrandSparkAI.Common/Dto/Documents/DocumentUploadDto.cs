namespace MyAiChatApp.Common.Dto;
using Microsoft.AspNetCore.Http;
/**
 * 用于上传文档
 */
public class DocumentUploadDto
{
    public IFormFile? File { get; set; } // 用户上传的文件
    public string? Description { get; set; } // 文件的可选描述
    
    public bool IsKnowledgeArticle { get; set; } = false; // 新增标志位
}