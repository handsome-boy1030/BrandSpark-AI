namespace MyAiChatApp.Common.VO
{
    /// <summary>
    /// 用于前端展示思维导图列表的视图对象
    /// </summary>
    public class MindMapSessionVo
    {
        public long Id { get; set; }
        
        public string Title { get; set; } = string.Empty;
        
        public DateTime CreateTime { get; set; }
        
        public DateTime UpdateTime { get; set; }
    }
}