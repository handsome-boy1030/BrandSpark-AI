using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MyAiChatApp.Common.Entities;

[Table("Documents")]
public class Document
{
    [Key]
    public long Id { get; set; }
    public long UserId { get; set; } // 哪个用户上传的文档
    
    [Required]
    [MaxLength(255)]
    public string Title { get; set; } // 文档的正式标题，用于在知识库中显示

    [Required]
    [MaxLength(50)]
    public string Status { get; set; } = "Processing"; // 状态: Processing, Active, Archived

    public bool IsKnowledge { get; set; } = false; // 是否为正式的知识库文章
    public string? FileName { get; set; } // 原始文件名
    public string? FilePath { get; set; } // 文件在服务器上的存储路径
    public string? MimeType { get; set; } // 文件MIME类型
    public long FileSize { get; set; } // 文件大小
    public string? Description { get; set; }
    public DateTime UpdateTime { get; set; } = DateTime.UtcNow;
    // [Required]
    public long? ChatSessionId { get; set; } // 会话Id
    public string? Url { get; set; } //预览地址

    public virtual ChatSession? ChatSession { get; set; }
    // 导航属性
    public ICollection<DocumentChunk> Chunks { get; set; } = new List<DocumentChunk>();
    public virtual ICollection<DocumentTag> DocumentTags { get; set; } = new List<DocumentTag>(); 
}