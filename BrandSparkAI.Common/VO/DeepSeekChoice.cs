namespace MyAiChatApp.Common.VO;

public class DeepSeekChoice
{
    [System.Text.Json.Serialization.JsonPropertyName("message")]
    public DeepSeekMessage? Message { get; set; }
}