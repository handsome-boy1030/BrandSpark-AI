using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MyAiChatApp.Common.Entities;

[Table("Images")]
public class Image
{
    [Key]
    public long Id { get; set; }
    public long UserId { get; set; } // 哪个用户上传的图片
    public string? FileName { get; set; } // 原始文件名
    public string? StoredFileName { get; set; } // 服务器上存储的文件名 (UUID + 原始后缀)
    public string? FilePath { get; set; } // 文件在服务器上的存储路径 (相对路径或完整路径)
    public string? MimeType { get; set; } // 文件MIME类型
    public long FileSize { get; set; } // 文件大小 (Bytes)
    public DateTime UpdateTime { get; set; } = DateTime.UtcNow;
    public string? Url { get; set; } //预览地址
    
    // 添加这个外键属性，用于关联到某条具体的消息
    public long? ChatMessageId { get; set; }
    public virtual ChatMessage? ChatMessage { get; set; }
}