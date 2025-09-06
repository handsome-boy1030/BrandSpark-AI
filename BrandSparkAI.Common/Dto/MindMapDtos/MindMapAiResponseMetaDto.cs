using System.Text.Json.Serialization;

namespace MyAiChatApp.Common.Dto.MindMapDtos;
/**
 * 这个 DTO 专门用来映射 AI 生成的 JSON 结构中 meta
 */
public class MindMapAiResponseMetaDto
{
    [JsonPropertyName("name")]
    public string Name { get; set; }//标题

    [JsonPropertyName("author")]
    public string Author { get; set; }

    [JsonPropertyName("version")]
    public string Version { get; set; }
}