using System.ComponentModel.DataAnnotations;

namespace MyAiChatApp.Common.Dto
{
    public class UpdateThemeDto
    {
        [Required(ErrorMessage = "Theme is required.")]
        [RegularExpression("^(light|dark)$")]
        public string? Theme { get; set; }
    }
}