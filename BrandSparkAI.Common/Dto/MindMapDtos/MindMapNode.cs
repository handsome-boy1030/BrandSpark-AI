using System.Text.Json.Serialization;

namespace MyAiChatApp.Common.Dto.MindMapDtos;
// 思维导图节点
public class MindMapNode
{
    [JsonPropertyName("id")]
    public string id { get; set; } = string.Empty; // 节点的唯一ID

    [JsonPropertyName("topic")]
    public string topic { get; set; } = string.Empty; // 节点文本

    [JsonPropertyName("children")]
    public List<MindMapNode>? children { get; set; } // 子节点列表
}