using Aliyun.OSS;
using Microsoft.Extensions.Options;
using MyAiChatApp.Core.Option;

namespace MyAiChatApp.Core.Services.IServices
{
    public class OssService : IOssService
    {
        private readonly OssOptions _options;
        private readonly IOss _client;

        public OssService(IOptions<OssOptions> options)
        {
            _options = options.Value;
            _client = new OssClient(_options.Endpoint, _options.AccessKeyId, _options.AccessKeySecret);
        }

        /**
         * 异步上传文件到OSS
         */
        public async Task<string> UploadAsync(string objectName, Stream fileStream)
        {
            try
            {
                // 异步上传
                await Task.Run(() => _client.PutObject(_options.BucketName, objectName, fileStream));

                // 构建并返回公开可访问的URL
                // 注意：确保您的Bucket权限是“公共读”
                return $"https://{_options.BucketName}.{_options.Endpoint}/{objectName}";
            }
            catch (Exception e)
            {
                Console.WriteLine($"OSS上传错误{e.Message}");
                throw;
            }
        }

        /**
         * 异步从OSS删除文件。
         */
        public async Task<bool> DeleteAsync(string objectName)
        {
            try
            {
                await Task.Run(() => _client.DeleteObject(_options.BucketName, objectName));
                return true;
            }
            catch (Exception)
            {
                // 在真实项目中，这里应该有更详细的日志记录
                return false;
            }
        }

        /**
         * 从OSS流式下载私有文件
         */
        public async Task<Stream> DownloadStreamAsync(string objectName)
        {
            return await Task.Run(() => {
                // GetObject 方法会返回一个包含流的对象
                var ossObject = _client.GetObject(_options.BucketName, objectName);
                // 返回文件内容的流
                return ossObject.Content;
            });
        }
    }
}