using System.Text.Json.Serialization;

namespace MyAiChatApp.Common.Request;

/**
 * 嵌入服务的DTO
 */
public class LocalEmbeddingRequest
{
    // 使用 JsonPropertyName 来确保序列化为 JSON 时字段名为 "model"
    [JsonPropertyName("model")]
    public string Model { get; set; } = string.Empty;

    // Ollama 嵌入API接受单个 prompt 字符串，而不是数组
    [JsonPropertyName("prompt")]
    public string Prompt { get; set; } = string.Empty;

}