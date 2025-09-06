namespace MyAiChatApp.Common.VO
{
    public class UserVo
    {
        public long UserId { get; set; }
        
        public string? Username { get; set; }
        public string? Email { get; set; } // Email 可以为空
        public string? FullName { get; set; }

        public string? AvatarUrl { get; set; }

        public DateTime CreateTime { get; set; }
        public DateTime? UpdateTime { get; set; }
    }
}