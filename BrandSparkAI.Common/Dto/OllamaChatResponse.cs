using System.Text.Json.Serialization;

namespace MyAiChatApp.Common.Dto;

// 用于解析 Ollama 流式响应的每一行JSON
public class OllamaChatResponse
{
    [JsonPropertyName("model")]
    public string Model { get; set; } = string.Empty;

    [JsonPropertyName("created_at")]
    public DateTime CreateTime { get; set; }

    [JsonPropertyName("message")]
    public OllamaMessageDto? Message { get; set; }

    [JsonPropertyName("done")]
    public bool Done { get; set; }
}