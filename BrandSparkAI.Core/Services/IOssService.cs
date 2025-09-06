namespace MyAiChatApp.Core.Services;

public interface IOssService
{
    /// <summary>
    /// 异步上传文件到OSS。
    /// </summary>
    /// <param name="objectName">在OSS中存储的文件名（路径）。</param>
    /// <param name="fileStream">要上传的文件流。</param>
    /// <returns>上传成功后的公开访问URL。</returns>
    Task<string> UploadAsync(string objectName, Stream fileStream);

    /// <summary>
    /// 异步从OSS删除文件。
    /// </summary>
    /// <param name="objectName">要删除的OSS中的文件名（路径）。</param>
    /// <returns>是否删除成功。</returns>
    Task<bool> DeleteAsync(string objectName);
    /**
     * 从OSS流式下载私有文件
     */
    Task<Stream> DownloadStreamAsync(string objectName);
}