using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MyAiChatApp.Common.Entities;

[Table("DocumentChunks")]
public class DocumentChunk
{
    [Key]
    public long Id { get; set; }
    public long DocumentId { get; set; } // 所属文档ID
    public int ChunkIndex { get; set; } // 片段在文档中的顺序
    public string Content { get; set; } = string.Empty; // 片段的文本内容
    public float[] Embedding { get; set; } = Array.Empty<float>(); // 片段的向量嵌入

    // public string? HtmlContent { get; set; } // 可为空的 HTML 内容，用于前端展示
    // 导航属性
    [ForeignKey("DocumentId")]
    public Document Document { get; set; } = null!; // 关联的文档
}