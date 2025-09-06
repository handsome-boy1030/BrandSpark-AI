namespace MyAiChatApp.Common.VO;

public class DeepSeekMessage
{
    [System.Text.Json.Serialization.JsonPropertyName("content")]
    public string? Content { get; set; }
}