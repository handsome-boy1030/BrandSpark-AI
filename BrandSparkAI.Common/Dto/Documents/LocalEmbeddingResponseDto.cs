using System.Text.Json.Serialization;

namespace MyAiChatApp.Common.Dto;
/**
 * 接收本地嵌入服务响应的DTO
 */
public class LocalEmbeddingResponseDto
{
    [JsonPropertyName("embedding")]
    public List<float> Embedding { get; set; }
    public string Model { get; set; } = string.Empty;
    public int Dimension { get; set; }
}