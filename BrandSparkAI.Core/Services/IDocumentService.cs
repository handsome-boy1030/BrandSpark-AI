using MyAiChatApp.Common.Dto;
using MyAiChatApp.Common.VO;

namespace MyAiChatApp.Core.Services;

public interface IDocumentService
{
    //传并处理文档，将其内容分割并生成嵌入。
    Task<DocumentVo> UploadAndProcessDocumentAsync(DocumentUploadDto documentDto, long userId, CancellationToken cancellationToken);
    
    /// 获取该用户全部文档
    Task<List<DocumentVo>> GetUserDocumentsAsync(long userId);
    
    //删除指定文档及其所有片段。
    Task<bool> DeleteDocumentAsync(long documentId, long userId);
    /**
     * 获取指定会话的文档
     */
    Task<List<DocumentVo>> GetDocumentsForSessionAsync(long sessionId, long userId);
    
    
    /**
     * 获取文档内容以供预览或下载。
     */
    Task<(Stream Stream, string ContentType, string FileName)> GetDocumentContentAsync(long documentId, long userId);
}