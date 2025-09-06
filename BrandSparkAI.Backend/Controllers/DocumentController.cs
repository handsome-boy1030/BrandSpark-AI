using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MyAiChatApp.Common.constant;
using MyAiChatApp.Common.Dto;
using MyAiChatApp.Common.utils;
using MyAiChatApp.Core.Filters;
using MyAiChatApp.Core.Services;

namespace MyAiChatApp.Backend.Controllers;

/**
 * 文件上传
 */
[ApiController]
[Route("/documents")]
[Authorize]
public class DocumentController(IDocumentService documentService, ILogger<DocumentController> logger) : ControllerBase
{
    /**
     * 上传文档并进行处理（分割、嵌入）。
     */
    [HttpPost("upload")]
    [InjectUserId]
    [Consumes("multipart/form-data")] // 声明这是一个文件上传接口
    public async Task<IActionResult> UploadDocument([FromForm] DocumentUploadDto documentDto, long userId,
        CancellationToken cancellationToken)
    {
        try
        {
            var document = await documentService.UploadAndProcessDocumentAsync(documentDto, userId, cancellationToken);
            return Ok(AjaxResult.Success(document));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, MessageConstant.DocumentUploadFailed);
            return StatusCode(500, AjaxResult.Error(MessageConstant.DocumentUploadFailed + ex.Message));
        }
    }

    /**
     * 获取该用户全部文档
     */
    [HttpGet]
    [InjectUserId]
    public async Task<IActionResult> GetDocuments(long userId)
    {
        var documents = await documentService.GetUserDocumentsAsync(userId);
        return Ok(AjaxResult.Success(documents));
    }
    /**
     * 获取指定会话的文档
     */
    [HttpGet("session/{sessionId}")]
    [InjectUserId]
    public async Task<IActionResult> GetDocumentsForSession(long sessionId, long userId)
    {
        var documents = await documentService.GetDocumentsForSessionAsync(sessionId, userId);
        return Ok(AjaxResult.Success(documents));
    }
    /**
   * 删除指定文档
   */
    [HttpDelete("{Id}")] // RESTful风格的删除路由
    [InjectUserId]
    public async Task<IActionResult> DeleteDocument(long id, long userId)
    {
        var success = await documentService.DeleteDocumentAsync(id, userId);

        if (success)
        {
            return Ok(AjaxResult.Success("文档删除成功"));
        }
        
        return NotFound(AjaxResult.Error("文档不存在或您无权删除。"));
    }
    /**
   * 预览指定文档。
   * 浏览器会根据返回的 Content-Type 尝试直接渲染文件（如PDF, TXT, 图片），
   * 或触发下载（如Word, Excel等浏览器不直接支持的格式）。
   */
    [HttpGet("preview/{id}")] 
    [InjectUserId]
    public async Task<IActionResult> PreviewDocument(long id, long userId)
    {
        try
        {
            var (stream, contentType, fileName) = await documentService.GetDocumentContentAsync(id, userId);

            return File(stream, contentType, fileName);
        }
        catch (FileNotFoundException ex)
        {
            logger.LogWarning(ex, "用户 {UserId} 尝试预览文档 {DocumentId} 失败: {Message}", userId, id, ex.Message);
            return NotFound(AjaxResult.Error(ex.Message)); // 404 Not Found
        }
        catch (InvalidOperationException ex)
        {
            logger.LogError(ex, "用户 {UserId} 尝试预览文档 {DocumentId} 时文件操作失败: {Message}", userId, id, ex.Message);
            return StatusCode(500, AjaxResult.Error("无法读取文件内容：" + ex.Message)); // 500 Internal Server Error
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "用户 {UserId} 预览文档 {DocumentId} 时发生未预期错误。", userId, id);
            return StatusCode(500, AjaxResult.Error("预览文档时发生错误：" + ex.Message)); // 500 Internal Server Error
        }
    }
}