using System.Text.Json.Serialization;

namespace MyAiChatApp.Common.Dto;

public class OllamaMessageDto
{
    [JsonPropertyName("role")]
    public string Role { get; set; } = string.Empty;

    [JsonPropertyName("content")]
    public string Content { get; set; } = string.Empty;

    // LLaVA 通过这个字段接收 Base64 编码的图片
    [JsonPropertyName("images")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<string>? Images { get; set; } 
}