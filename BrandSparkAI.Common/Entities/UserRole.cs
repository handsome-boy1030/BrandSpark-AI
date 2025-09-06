using System.ComponentModel.DataAnnotations.Schema;

namespace MyAiChatApp.Common.Entities
{
    // 这个类本身不需要 [Key]，EF Core 会根据复合主键配置来识别
    public class UserRole
    {
        // 复合主键的一部分，也是外键
        public long UserId { get; set; }
        
        [ForeignKey(nameof(UserId))]
        public virtual User? User { get; set; }

        // 复合主键的另一部分，也是外键
        public int RoleId { get; set; }
        
        [ForeignKey(nameof(RoleId))]
        public virtual Role? Role { get; set; }
    }
}