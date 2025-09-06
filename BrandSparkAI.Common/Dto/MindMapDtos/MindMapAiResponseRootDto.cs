using System.Text.Json.Serialization;

namespace MyAiChatApp.Common.Dto.MindMapDtos;

/**
* 对应 AI 生成 JSON 的顶层结构： 这个 DTO 专门用来映射 AI 生成的整个 JSON 字符串的顶层结构
*/
public class MindMapAiResponseRootDto
{
    [JsonPropertyName("meta")]
    public MindMapAiResponseMetaDto Meta { get; set; }

    [JsonPropertyName("format")]
    public string Format { get; set; }

    // 注意：data 字段的结构可能非常复杂，我们这里只需要它的存在，实际内容由前端G6处理
    [JsonPropertyName("data")]
    public MindMapNode Data { get; set; } // 可以是 object 或 JsonElement，这里用 object 避免过度解析
}