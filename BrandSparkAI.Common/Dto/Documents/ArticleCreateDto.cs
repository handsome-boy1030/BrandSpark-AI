// BrandSparkAI.Common/Dto/KnowledgeBase/ArticleCreateDto.cs

using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace MyAiChatApp.Common.Dto.Documents;

/// <summary>
/// 用于通过API直接创建知识文章的数据传输对象
/// </summary>
public class ArticleCreateDto
{
    /// <summary>
    /// 文章标题
    /// </summary>
    [Required(ErrorMessage = "文章标题不能为空")]
    [StringLength(200, ErrorMessage = "标题长度不能超过200个字符")]
    public string Title { get; set; }

    /// <summary>
    /// 标签列表 (可选)
    /// </summary>
    public List<string>? Tags { get; set; }

    /// <summary>
    /// 文章描述 (可选)
    /// </summary>
    [StringLength(500, ErrorMessage = "描述长度不能超过500个字符")]
    public string? Description { get; set; }
    
    /// <summary>
    /// 关联的上传文件 (可选)
    /// 如果你希望通过一个接口同时处理元数据和文件上传，可以使用这个属性。
    /// 这是一种替代在 DocumentController 中添加标志位的方法。
    /// </summary>
    public IFormFile? File { get; set; }
    
    /// <summary>
    /// 纯文本内容 (可选)
    /// 用于创建没有实体文件的“虚拟”知识文章。
    /// </summary>
    public string? Content { get; set; }
}