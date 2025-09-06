namespace MyAiChatApp.Common.Status;

/// <summary>
/// 定义文档/知识文章的所有可能状态
/// </summary>
public static class DocumentStatus
{
    /// <summary>
    /// 正在处理中：文件已上传，后台正在进行解析、分割、嵌入等操作。
    /// 此状态下，文档不应被RAG检索。
    /// </summary>
    public const string Processing = "Processing";

    /// <summary>
    /// 激活/已发布：文档处理完成，内容有效，可以被搜索和RAG检索。
    /// 这是知识库中的主要状态。
    /// </summary>
    public const string Active = "Active";

    /// <summary>
    /// 归档：文档已过时或不再常用，但仍需保留。
    /// 默认情况下，归档文档不应出现在常规搜索结果中，但可以被专门查找。
    /// </summary>
    public const string Archived = "Archived";

    /// <summary>
    /// 处理失败：后台处理过程中发生不可恢复的错误。
    /// 此状态的文档应被标记，并可能提供重新处理或删除的选项。
    /// </summary>
    public const string Failed = "Failed";
    
    // 未来可以扩展，例如：
    // public const string PendingApproval = "PendingApproval"; // 待审批
}