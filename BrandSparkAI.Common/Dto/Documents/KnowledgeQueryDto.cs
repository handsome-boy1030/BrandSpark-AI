//用于查询
public class KnowledgeQueryDto
{
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 10;
    public string? SearchTerm { get; set; } // 搜索关键词
    public List<string>? Tags { get; set; } // 按标签筛选
}