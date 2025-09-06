using MyAiChatApp.Common.Dto;
using MyAiChatApp.Common.VO;

namespace MyAiChatApp.Core.Services;

public interface IImageService
{
    /**
     * 上传图片
     */
    Task<ImageVo> UploadImageAsync(UploadImageDto file, long userId, CancellationToken cancellationToken);

    /**
     * 删除图片
     */
    Task<bool> DeleteImageAsync(long id, long userId);

    /*
     * 获取指定会话的文档
     */
    Task<List<ImageVo>> GetImagesForSessionAsync(long sessionId, long userId);
    /**
     * 从数据库获取图片信息
     */
    Task<(string ObjectName, string MimeType)?> GetImageInfoByIdAsync(long id);
}