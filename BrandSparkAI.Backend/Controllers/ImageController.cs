using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MyAiChatApp.Common.constant;
using MyAiChatApp.Common.Dto;
using MyAiChatApp.Common.utils;
using MyAiChatApp.Core.Filters;
using MyAiChatApp.Core.Services;

namespace MyAiChatApp.Backend.Controllers;

[ApiController]
[Route("/images")]
[Authorize]
public class ImageController(IImageService imageService, ILogger<ImageController> logger, IOssService ossService) : ControllerBase
{
    private readonly IOssService _ossService = ossService;

    [HttpPost("upload")]
    [Consumes("multipart/form-data")]
    [InjectUserId]
    public async Task<IActionResult> UploadImage([FromForm] UploadImageDto file, long userId,
        CancellationToken cancellationToken)
    {
        try
        {
            var uploadedImage = await imageService.UploadImageAsync(file, userId, cancellationToken);
            return Ok(AjaxResult.Success(uploadedImage));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, ImageConstant.UploadFailed);
            return StatusCode(500, AjaxResult.Error(ImageConstant.UploadFailed));
        }
    }

    /**
    * 删除指定图片
    */
    [HttpDelete("{id}")] // RESTful风格的删除路由
    [InjectUserId]
    public async Task<IActionResult> DeleteImage(long id, long userId)
    {
        var success = await imageService.DeleteImageAsync(id, userId);

        if (success)
        {
            return Ok(AjaxResult.Success("图片删除成功"));
        }

        return NotFound(AjaxResult.Error("图片不存在或您无权删除。"));
    }

    /**
     * 获取指定会话的图片
     */
    [HttpGet("session/{sessionId}")]
    [InjectUserId]
    public async Task<IActionResult> GetImagesForSession(long sessionId, long userId)
    {
        var images = await imageService.GetImagesForSessionAsync(sessionId, userId);
        return Ok(AjaxResult.Success(images));
    }
    
    // --- 【图片安全代理端点】 ---
    [HttpGet("view/{id}")]
    [AllowAnonymous] 
    public async Task<IActionResult> GetImageView(long id)
    {
        try
        {
            // 1. 从数据库获取图片信息（主要是存储在OSS中的文件名/路径 和 MIME类型）
            var imageInfo = await imageService.GetImageInfoByIdAsync(id);
            if (imageInfo == null)
            {
                logger.LogWarning("请求的图片ID {ImageId} 不存在。", id);
                return NotFound();
            }

            // 2. 从OSS流式下载私有文件
            var fileStream = await _ossService.DownloadStreamAsync(imageInfo.Value.ObjectName);
            if (fileStream == null)
            {
                logger.LogError("图片ID {ImageId} 在数据库中存在，但在OSS中找不到对应的文件 {ObjectName}。", id, imageInfo.Value.ObjectName);
                return NotFound();
            }
            
            // 3. 将文件流直接作为响应返回给浏览器
            // FileStreamResult 会负责正确地处理流的释放
            return new FileStreamResult(fileStream, imageInfo.Value.MimeType)
            {
                // 启用范围处理，允许浏览器进行分段加载（对于大图或视频很重要）
                EnableRangeProcessing = true 
            };
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "获取图片ID {ImageId} 的视图时发生错误。", id);
            return StatusCode(500, "无法获取图片资源。");
        }
    }
}