using System.ComponentModel.DataAnnotations;

namespace MyAiChatApp.Common.Entities
{
    public class Role
    {
        [Key] public int Id { get; set; }

        [Required] [MaxLength(50)] public string Name { get; set; } // 例如: "Admin", "User", "Guest"

        // 一个角色可以被多个用户拥有
        public virtual ICollection<UserRole> UserRoles { get; set; } = new List<UserRole>();
    }
}