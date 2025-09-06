using System.ComponentModel.DataAnnotations;
using MyAiChatApp.Common.Exceptions;

// 需要这个来使用 [Index] 注解

namespace MyAiChatApp.Common.Entities
{
    public class User
    {
        // 我们使用 string 作为主键类型，更加灵活
        [Key] public long Id { get; set; }

        [Required] [MaxLength(100)] public string? Username { get; set; }

        [MaxLength(255)] public string? Email { get; set; } // Email 可以为空

        [Required] public string? Password { get; set; } // 只存储哈希后的密码

        [MaxLength(100)] public string? FullName { get; set; }

        public string? AvatarUrl { get; set; }

        public DateTime CreateTime { get; set; }

        public DateTime? UpdateTime { get; set; }


        // --- 关系导航属性 ---
        // 一个用户可以有多条聊天记录
        public virtual ICollection<ChatMessage> ChatMessages { get; set; } = new List<ChatMessage>();

        // 一个用户可以有一条设置记录 (一对一关系)
        public virtual UserSettings? UserSettings { get; set; }

        //个用户可以有多个角色
        public virtual ICollection<UserRole> UserRoles { get; set; } = new List<UserRole>();
        //思维导图
        public ICollection<MindMapSession> MindMapSessions { get; set; } = new List<MindMapSession>();
    }
}