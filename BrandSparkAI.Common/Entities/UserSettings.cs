using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MyAiChatApp.Common.Entities
{
    [Table("User_Settings")] // 建议明确指定表名，与数据库中的实际表名一致
    public class UserSettings
    {
        [Key]
        public long UserId { get; set; }

        [Required]
        [MaxLength(50)]
        public string Theme { get; set; } = "light"; // UI主题

        public string? AiPersona { get; set; } // 自定义AI人设 (可以为空)

        [Required]
        [MaxLength(20)]
        public string Language { get; set; } = "zh-CN"; // 偏好语言

        // AI 回复的随机性：通常在 0.0 到 2.0 之间
        [Column(TypeName = "decimal(3,2)")] // 数据库列类型：总共3位，2位小数，例如 0.70, 1.50
        public decimal Temperature { get; set; } = 0.7m; // 默认值

        // AI 回复的多样性：通常在 0.0 到 1.0 之间
        [Column(TypeName = "decimal(3,2)")] // 数据库列类型：总共3位，2位小数，例如 0.90, 0.95
        public decimal TopP { get; set; } = 0.9m; // 默认值

        [Required] 
        [MaxLength(100)]
        public string AiModelName { get; set; } = "deepseek-chat"; // 默认模型名称

        public virtual User User { get; set; } = null!; // 使用 null! 告知编译器该属性在加载后不会为 null
    }
}