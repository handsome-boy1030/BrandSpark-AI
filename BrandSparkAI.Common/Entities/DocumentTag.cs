
using MyAiChatApp.Common.Entities;
//文件标签表
public class DocumentTag
{
    public long DocumentId { get; set; }
    public virtual Document Document { get; set; }

    public long TagId { get; set; }
    public virtual Tag Tag { get; set; }
}