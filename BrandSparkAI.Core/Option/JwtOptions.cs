namespace MyAiChatApp.Core.Option;

public class JwtOptions
{
    public const string SectionName = "Jwt";
    public string? Issuer { get; set; } // 签发人
    public string? Audience { get; set; } // 接收人
    public double ExpiryInMinutes { get; set; } // 有效时长
    public string? Key { get; set; } // 密钥 (必须足够长和复杂)
}