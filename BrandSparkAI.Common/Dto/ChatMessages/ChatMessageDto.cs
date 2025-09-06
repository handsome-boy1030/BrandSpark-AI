namespace MyAiChatApp.Common.Dto.ChatMessages;

//询问架构
public class ChatMessageDto
{
    public string? Role { get; set; }
    public string? Content { get; set; }
    
    public List<ImageDto>? Images { get; set; } 
    
    public List<DocumentDto>? Documents { get; set; } 
    
}