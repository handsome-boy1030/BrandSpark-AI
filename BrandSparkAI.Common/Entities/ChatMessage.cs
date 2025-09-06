using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MyAiChatApp.Common.Entities
{
    public class ChatMessage
    {
        [Key] public long Id { get; set; } // 主键，EF Core 会自动识别并设为自增
        public string? Role { get; set; } // 角色，例如 "user" 或 "assistant"
        [Required] public string? Content { get; set; } // 消息内容
        [Required] public DateTime CreateTime { get; set; } // 创建时间
        [Required] public DateTime UpdateTime { get; set; } // 消息修改时间
        // 如果未来有用户系统，可以加一个 UserId 字段来关联用户
        [Required]
        public long UserId { get; set; }
        [ForeignKey(nameof(UserId))]
        public virtual User? User { get; set; }
        
        [Required] // 确保每条消息都必须属于一个对话
        public long ChatSessionId { get; set; }
        // 这个属性告诉 Entity Framework Core，ChatMessage 和 Image 之间存在一对多的关系。
        public virtual ICollection<Image> Images { get; set; } = new List<Image>();
        public virtual ICollection<Document> Documents { get; set; } = new List<Document>();
    }
}