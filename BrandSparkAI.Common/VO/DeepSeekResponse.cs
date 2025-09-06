namespace MyAiChatApp.Common.VO;

/**
 * 非流式的辅助方法
 */
public class DeepSeekResponse
{
    [System.Text.Json.Serialization.JsonPropertyName("choices")]
    public List<DeepSeekChoice>? Choices { get; set; }
}