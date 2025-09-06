namespace MyAiChatApp.Common.Dto.ChatMessages;

//用户的问题
public class ChatDto
{
    //对话列表Id
    public long? SessionId { get; set; }
    
    //全部对话
    public List<ChatMessageDto>? Messages { get; set; }
    //文档ID列表
    public List<long>? DocumentIds { get; set; } = new(); 
    //图片
    public List<long>? ImageIds { get; set; } = new(); 
}