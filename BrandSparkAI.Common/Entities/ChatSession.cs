using System.ComponentModel.DataAnnotations;
//聊天列表实体
namespace MyAiChatApp.Common.Entities
{
    public class ChatSession
    {
        [Key] public long Id { get; set; } // 这个Id将作为我们ChatMessages表中的ConversationId

        [Required] public long UserId { get; set; }
        public virtual User? User { get; set; }

        [Required] [MaxLength(200)] public string? Title { get; set; } // 会话标题

        [Required] public DateTime CreateTime { get; set; }

        public DateTime UpdateTime { get; set; }

        // 导航属性，一个会话可以包含多条消息
        public virtual ICollection<ChatMessage> Messages { get; set; } = new List<ChatMessage>();
        // 一个会话可以关联多个文档
        public virtual ICollection<Document> Documents { get; set; } = new List<Document>();

        // 一个会话可以关联多张图片
        public virtual ICollection<Image> Images { get; set; } = new List<Image>();
    }
}