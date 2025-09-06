namespace MyAiChatApp.Common.Dto.MindMapDtos
{
 
    /// 请求扩展思维导图节点的DTO
 
    public class NodeExpansionRequestDto
    {
     
        /// 要扩展的节点的ID。
     
        public string NodeId { get; set; } = string.Empty;

     
        /// 要扩展的节点的文本内容。
     
        public string NodeText { get; set; } = string.Empty;

     
        /// 父节点的文本内容，用于提供上下文。
     
        public string? ParentNodeText { get; set; }

     
        /// 兄弟节点的文本内容列表，用于提供上下文。
     
        public List<string>? SiblingNodeTexts { get; set; } = new List<string>();


        /// 前思维导图的根节点主题，提供全局上下文。
        public string? RootNodeTopic { get; set; }
    }
}