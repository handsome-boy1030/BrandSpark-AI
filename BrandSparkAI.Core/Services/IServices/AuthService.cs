using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using MyAiChatApp.Common.constant;
using MyAiChatApp.Common.Dto;
using MyAiChatApp.Common.Entities;
using MyAiChatApp.Common.Exceptions;
using MyAiChatApp.Common.VO;
using MyAiChatApp.Core.config;
using MyAiChatApp.Core.Option;

namespace MyAiChatApp.Core.Services.IServices;

//dp是数据库
public class AuthService : IAuthService
{
    private readonly ApplicationDbContext _dp;
    private readonly JwtOptions _jwtOptions; // 用来持有配置实例的私有字段

    public AuthService(ApplicationDbContext dp, IOptions<JwtOptions> jwtOptions)
    {
        _dp = dp;
        _jwtOptions = jwtOptions.Value;
    }

    /**
     * 登录
     */
    public async Task<string> Login(LoginDto loginDto)
    {
        var username = loginDto.Username;
        var password = loginDto.Password;

        var user = await _dp.Users.SingleOrDefaultAsync(x => x.Username == username);
        // 1. 检查用户名是否已存在
        if (user == null)
        {
            throw new UserNotFoundException(MessageConstant.AccountNotFound);
        }

        //2.检查密码是否正确
        bool isPasswordValid = BCrypt.Net.BCrypt.Verify(password, user.Password);
        if (!isPasswordValid)
        {
            throw new InvalidPasswordException(MessageConstant.PasswordError);
        }

        // 3. 密码正确，生成 JWT
        return GenerateJwtToken(user);
    }

    /**
     * 注册
     */
    public async Task<User?> Register(RegisterDto registerDto)
    {
        // 1. 检查用户名是否已存在
        if (await _dp.Users.AnyAsync(u => u.Username == registerDto.Username))
        {
            // 用户名已存在，注册失败
            return null;
        }

        // 2. 创建新用户对象
        var user = new User
        {
            Username = registerDto.Username,
            // 3. 对明文密码进行哈希处理
            Password = BCrypt.Net.BCrypt.HashPassword(registerDto.Password),
            CreateTime = DateTime.UtcNow,
        };

        // 4. 将新用户存入数据库
        _dp.Users.Add(user);
        await _dp.SaveChangesAsync();

        // 5. 返回创建成功的用户对象
        return user;
    }

    /**
     * 获取用户信息
     * <param name="userId"></param>
     */
    public async Task<UserVo> GetInfo(long userId)
    {
        var user = await _dp.Users.FindAsync(userId);
        if (user == null)
        {
            throw new UserNotFoundException(MessageConstant.AccountNotFound);
        }

        //返回信息
        UserVo userVo = new UserVo
        {
            UserId = user.Id,
            Username = user.Username,
            Email = user.Email,
            FullName = user.FullName,
            AvatarUrl = user.AvatarUrl,
            CreateTime = user.CreateTime,
            UpdateTime = user.UpdateTime,
        };
        return userVo;
    }

    /**
     * 获取指定用户的设置
     */
    public async Task<UserSettingsVo> GetUserSettingsAsync(long userId)
    {
        var settings = await _dp.UserSettings.AsNoTracking() // 只读查询，性能更高
            .FirstOrDefaultAsync(s => s.UserId == userId);

        if (settings == null)
        {
            // 如果数据库中没有记录，返回一个包含默认值的VO对象
            return new UserSettingsVo
            {
                Theme = "light",
                Language = "zh-CN",
                AiPersona = null
            };
        }

        // 将实体映射到VO
        return new UserSettingsVo
        {
            Theme = settings.Theme,
            Language = settings.Language,
            AiPersona = settings.AiPersona
        };
    }

    /**
     * 更新用户的UI主题
     */
    public async Task<UserSettingsVo> UpdateThemeAsync(long userId, string theme)
    {
        var settings = await _dp.UserSettings.FindAsync(userId);

        if (settings == null)
        {
            // 如果用户还没有设置记录，就为他创建一个新的
            settings = new UserSettings { UserId = userId, Theme = theme };
            _dp.UserSettings.Add(settings);
        }
        else
        {
            // 如果已有记录，则更新主题
            settings.Theme = theme;
        }

        await _dp.SaveChangesAsync();

        // 返回更新后的设置VO
        return new UserSettingsVo
        {
            Theme = settings.Theme,
            Language = settings.Language,
            AiPersona = settings.AiPersona
        };
    }

    /**
     * 生成token
     */
    private string GenerateJwtToken(User user)
    {
        var tokenHandler = new JwtSecurityTokenHandler();
        var key = Encoding.ASCII.GetBytes(_jwtOptions.Key!);
        // 这是 JWT 的 Payload (载荷)，包含了你想在 Token 中携带的信息
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.Name, user.Username!),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()) // JWT ID，确保唯一性
        };
        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims), //携带的信息
            Expires = DateTime.UtcNow.AddMinutes(_jwtOptions.ExpiryInMinutes), //时间
            Issuer = _jwtOptions.Issuer,
            Audience = _jwtOptions.Audience,
            SigningCredentials =
                new SigningCredentials(new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256Signature)
        };
        var token = tokenHandler.CreateToken(tokenDescriptor);
        return tokenHandler.WriteToken(token);
    }
}