using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using MyAiChatApp.Common.Dto;
using MyAiChatApp.Common.Entities;
using MyAiChatApp.Common.VO;
using MyAiChatApp.Core.config;
using Microsoft.AspNetCore.Hosting;

namespace MyAiChatApp.Core.Services.IServices;

public class ImageService(
    ApplicationDbContext db,
    ILogger<ImageService> logger,
    IOssService ossService,
    IWebHostEnvironment env)
    : IImageService
{
    /**
      * 上传图片
      */
    public async Task<ImageVo> UploadImageAsync(UploadImageDto fileDto, long userId,
        CancellationToken cancellationToken)
    {
        var file = fileDto.File;
        var fileExtension = Path.GetExtension(file.FileName);
        //定义在OSS中的存储路径和文件名
        var storedFileName = $"{Guid.NewGuid()}{fileExtension}";
        var objectName = $"image/{storedFileName}";
        string fileUrl;
        try
        {
            //使用IOssService上传
            await using var stream = file.OpenReadStream();
            fileUrl = await ossService.UploadAsync(objectName, stream);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "上传图片到OSS失败。");
            throw; // 重新抛出异常，让全局异常处理器捕获
        }

        //插入数据库
        var image = new Image
        {
            UserId = userId,
            FileName = file.FileName,
            StoredFileName = storedFileName,
            FilePath = objectName,
            MimeType = file.ContentType,
            FileSize = file.Length,
            UpdateTime = DateTime.Now,
            Url = fileUrl
        };
        db.Images.Add(image);
        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation($"图片名：{file.FileName} ,上传用户 {userId},图片Id {image.Id}");
        return new ImageVo
        {
            Id = image.Id,
            FileName = image.FileName,
            FileSize = image.FileSize,
            Url =  $"/images/view/{image.Id}",
            UpdateTime = image.UpdateTime.ToString("yyyy-MM-dd HH:mm:ss")
        };
    }

    /**
     * 删除图片
     */
    public async Task<bool> DeleteImageAsync(long id, long userId)
    {
        var image = await db.Images.FirstOrDefaultAsync(i => i.Id == id && i.UserId == userId);
        if (image == null)
        {
            return false;
        }

        // 1. 从OSS删除文件
        try
        {
            if (image.FilePath != null) await ossService.DeleteAsync(image.FilePath); // 使用存储的objectName删除
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "从OSS删除图片物理文件失败: {FilePath}", image.FilePath);
        }

        // 2. 删除数据库记录
        db.Images.Remove(image);
        await db.SaveChangesAsync();

        return true;
    }

    /*
     * 获取指定会话的所有图片
     */
    public async Task<List<ImageVo>> GetImagesForSessionAsync(long sessionId, long userId)
    {
        //验证用户是否有权访问此会话
        var hasAccess = await db.ChatSessions.AnyAsync(s => s.Id == sessionId && s.UserId == userId);
        if (!hasAccess)
        {
            return new List<ImageVo>();
        }

        var imagesForSession = await db.ChatMessages
            .AsNoTracking()
            // 1. 筛选出属于正确会话和用户的消息
            .Where(m => m.ChatSessionId == sessionId && m.UserId == userId)
            // 2. 从这些消息中，选择它们包含的图片集合 (SelectMany 会将多个图片集合“拍平”成一个列表)
            .SelectMany(m => m.Images)
            // 3. 按时间倒序排列所有找到的图片
            .OrderByDescending(i => i.UpdateTime)
            // 4. 将 Image 实体映射为 ImageVo 数据传输对象
            .Select(i => new ImageVo
            {
                Id = i.Id,
                FileName = i.FileName,
                FileSize = i.FileSize,
                Url =  $"/images/view/{i.Id}",
                UpdateTime = i.UpdateTime.ToString("yyyy-MM-dd HH:mm:ss")
            })
            .ToListAsync();
        return imagesForSession;
    }
    /**
     * 从数据库获取图片信息
     */
    public async Task<(string ObjectName, string MimeType)?> GetImageInfoByIdAsync(long id)
    {
        // 我们只查询需要的两个字段，以提高性能
        var image = await db.Images
            .AsNoTracking()
            .Where(i => i.Id == id)
            .Select(i => new { ObjectName = i.FilePath, i.MimeType }) 
            .FirstOrDefaultAsync();
            
        if (image == null)
        {
            return null;
        }

        return (image.ObjectName, image.MimeType);
    }
}