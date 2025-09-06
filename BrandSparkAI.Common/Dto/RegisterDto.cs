using System.ComponentModel.DataAnnotations;

namespace MyAiChatApp.Common.Dto;
//注册
public class RegisterDto
{
    [Required]
    public string? Username { get; set; }
    [Required]
    [MinLength(6)][MaxLength(12)]
    public string? Password { get; set; }
}