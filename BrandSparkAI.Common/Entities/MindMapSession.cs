using System.ComponentModel.DataAnnotations.Schema;

//思维导图表
namespace MyAiChatApp.Common.Entities
{
    public class MindMapSession
    {
        public long Id { get; set; }
        public long UserId { get; set; }
        public string Title { get; set; } = string.Empty;

        // 使用 [Column(TypeName = "longtext")] 明确指定MySQL中的类型以存储大量JSON数据
        [Column(TypeName = "longtext")]
        public string MindMapDataJson { get; set; } = string.Empty;

        public DateTime CreateTime { get; set; }
        public DateTime UpdateTime { get; set; }

        // 如果您有User实体，可以建立外键关系
        public User? User { get; set; }
    }
}