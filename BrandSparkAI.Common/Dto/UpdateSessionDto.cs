using System.ComponentModel.DataAnnotations;

//会话重命名
namespace MyAiChatApp.Common.Dto
{
    public class UpdateSessionDto
    {
        [Required] [MaxLength(100)] public string? Title { get; set; }
    }
}