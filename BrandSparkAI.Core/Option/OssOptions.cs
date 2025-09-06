namespace MyAiChatApp.Core.Option
{
    public class OssOptions
    {
        public const string SectionName = "OssOptions";
        public string? Endpoint { get; set; }
        public string? BucketName { get; set; }
        public string? AccessKeyId { get; set; }
        public string? AccessKeySecret { get; set; }
    }
}