using MyAiChatApp.Common.Dto;
using MyAiChatApp.Common.Entities;
using MyAiChatApp.Common.VO;

namespace MyAiChatApp.Core.Services;

public interface IAuthService
{
    /**
     * 登录
     */
    Task<string> Login(LoginDto loginDto);

    /**
     * 注册
     */
    Task<User?> Register(RegisterDto registerDto);

    /**
     * 获取用户信息
     * <param name="userId"></param>
     */
    Task<UserVo> GetInfo(long userId);

    /**
     * 获取指定用户的设置
     */
    Task<UserSettingsVo> GetUserSettingsAsync(long userId);

    /**
     * 更新用户的UI主题
     */
    Task<UserSettingsVo> UpdateThemeAsync(long userId, string theme);
}