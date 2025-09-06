using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MyAiChatApp.Common.constant;
using MyAiChatApp.Common.Dto;
using MyAiChatApp.Common.utils;
using MyAiChatApp.Core.Filters;
using MyAiChatApp.Core.Services;

namespace MyAiChatApp.Backend.Controllers;


[ApiController]
[Route("[controller]")]
public class AuthController(ILogger<AuthController>? log, IAuthService authService) : ControllerBase
{
    /**
     * 登录
     */
    [HttpPost("/login")]
    public async Task<IActionResult> Login([FromBody] LoginDto loginDto)
    {
        log.LogInformation($"登录信息{loginDto.Username} {loginDto.Password}");
        var token = await authService.Login(loginDto);
        var result = AjaxResult.Success().With("token", token);
        return Ok(result);
    }

    /**
     * 注册
     */
    [HttpPost("/register")]
    public async Task<AjaxResult> Register([FromBody] RegisterDto registerDto)
    {
        log.LogInformation($"注册信息{registerDto.Username} {registerDto.Password}");
        var register = await authService.Register(registerDto);
        if (register == null)
        {
            return AjaxResult.Error(MessageConstant.AlreadyExists);
        }

        return AjaxResult.Success();
    }

    /**
     * 获取用户信息
     */
    [HttpGet("/getInfo")]
    [Authorize]
    public async Task<IActionResult> GetInfo()
    {
        var userIdString = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!long.TryParse(userIdString, out var userId))
        {
            return Unauthorized(AjaxResult.Error(CodeConstant.Unauthorized, MessageConstant.Unauthorized));
        }

        var userVo = await authService.GetInfo(userId);
        return Ok(AjaxResult.Success(userVo));
    }

    /**
     * 登出
     */
    [HttpPost("/logout")]
    public AjaxResult Logout()
    {
        return AjaxResult.Success();
    }

    /**
     * 获取当前用户的设置
     */
    [HttpGet("theme")]
    [InjectUserId]
    public async Task<IActionResult> GetSettings(long userId)
    {
        log.LogInformation($"Fetching settings for user {userId}");
        var settingsVo = await authService.GetUserSettingsAsync(userId);
        return Ok(AjaxResult.Success(settingsVo));
    }

    /**
     * 更新当前用户的UI主题
     */
    [HttpPut("settings")]
    [InjectUserId]
    public async Task<IActionResult> UpdateTheme([FromBody] UpdateThemeDto dto, long userId)
    {
        log.LogInformation($"用户 {userId} 更改主题为 '{dto.Theme}'");
        var updatedSettingsVo = await authService.UpdateThemeAsync(userId, dto.Theme!);
        return Ok(AjaxResult.Success(updatedSettingsVo));
    }
}