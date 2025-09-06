// 这个模型专门用来匹配流式数据块的结构
using System.Text.Json.Serialization;

namespace MyAiChatApp.Common.VO;

public class DeepSeekStreamChunk
{
    // 属性名和结构与流式响应的JSON块完全对应
    [JsonPropertyName("choices")]
    public Choice[]? choices { get; set; }

    public class Choice
    {
        [JsonPropertyName("delta")]
        public Delta? delta { get; set; }
    }

    public class Delta
    {
        [JsonPropertyName("content")]
        public string? content { get; set; }
    }
}