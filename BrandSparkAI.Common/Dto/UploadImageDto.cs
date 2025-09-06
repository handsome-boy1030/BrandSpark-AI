using Microsoft.AspNetCore.Http;

namespace MyAiChatApp.Common.Dto;

public class UploadImageDto
{
    public IFormFile? File { get; set; } // 用户上传的文件
    
    public long? ChatSessionId { get; set; } // 会话Id
}