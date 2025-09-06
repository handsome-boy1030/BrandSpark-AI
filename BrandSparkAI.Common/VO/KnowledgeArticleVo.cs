//用于列表展示
public class KnowledgeArticleVo
{
    public long Id { get; set; }
    public string Title { get; set; }
    public string Summary { get; set; } // AI生成的摘要，可以后续实现
    public List<string> Tags { get; set; }
    public string UpdateTime { get; set; }
    public long FileSize { get; set; }
}