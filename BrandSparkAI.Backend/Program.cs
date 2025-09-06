using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using MyAiChatApp.Core.Clients;
using MyAiChatApp.Core.Clients.IClients;
using MyAiChatApp.Core.config;
using MyAiChatApp.Core.Handlers;
using MyAiChatApp.Core.Option;
using MyAiChatApp.Core.Services;
using MyAiChatApp.Core.Services.IServices;
using OfficeOpenXml;

// using OfficeOpenXml.License;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
//设置EEplus非商业许可证的
ExcelPackage.License.SetNonCommercialOrganization("MyAiChatApp");

//添加controller服务
builder.Services.AddControllers().AddJsonOptions(options =>
{
    // 设置属性名不区分大小写(只对FromBody有效，对文件上传的multipart无效)
    options.JsonSerializerOptions.PropertyNameCaseInsensitive = true;
});
// 从 appsettings.json 的 "EmbeddingSettings" 节读取配置并绑定
builder.Services.Configure<EmbeddingSettings>(
    builder.Configuration.GetSection("EmbeddingSettings")
);

// 注册 Client
builder.Services.AddScoped<IOllamaChatClient, OllamaChatClient>();
// 注册 Embedding 客户端
builder.Services.AddScoped<IEmbeddingOllama, OllamaEmbeddingClient>();
// 注册通用的 HttpClient Factory
builder.Services.AddHttpClient();
// jwt 设置注册选项模式
builder.Services.Configure<JwtOptions>(
    builder.Configuration.GetSection(JwtOptions.SectionName)
);
//注册OSS配置
builder.Services.Configure<OssOptions>(
    builder.Configuration.GetSection(OssOptions.SectionName)
);
//注册 SignalR相当于 websocket 
builder.Services.AddSignalR();

//注册全局异常
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

// 注册业务服务
builder.Services.AddScoped<IChatService, ChatService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<ITokenizer, SharpTokenizer>();
builder.Services.AddScoped<IImageService, ImageService>();
builder.Services.AddScoped<IDocumentService, DocumentService>();
builder.Services.AddScoped<IMindMapService, MindMapService>();
builder.Services.AddScoped<IKnowledgeBaseService, KnowledgeBaseService>();
builder.Services.AddScoped<IOssService, OssService>(); 

//从 appsettings.json 读取连接字符串，这是最佳实践
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
//配置数据库设置
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseMySql(connectionString, ServerVersion.AutoDetect(connectionString),
        mysqlOptions =>
        {
            // 明确指定迁移程序集的名称
            mysqlOptions.MigrationsAssembly("BrandSparkAI.Core");
        }
    )
);
// 配置 JWT 认证服务
var jwtOptions = builder.Configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>();
var key = Encoding.ASCII.GetBytes(jwtOptions.Key);
builder.Services.AddAuthentication(option =>
{
    option.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    option.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
}).AddJwtBearer(options =>
{
    options.RequireHttpsMetadata = false; // 开发时可设为 false
    options.SaveToken = true;
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(key),
        ValidateIssuer = true,
        ValidIssuer = jwtOptions?.Issuer,
        ValidateAudience = true,
        ValidAudience = jwtOptions?.Audience,
        ValidateLifetime = true,
        ClockSkew = TimeSpan.Zero
    };
    // 允许 JWT 认证服务从 URL 查询字符串中获取 Token
    options.Events = new JwtBearerEvents
    {
        OnMessageReceived = context =>
        {
            var accessToken = context.Request.Query["access_token"];
            var path = context.HttpContext.Request.Path;
            if ((!string.IsNullOrEmpty(accessToken)) && (path.StartsWithSegments("/chatHub")))
            {
                context.Token = accessToken;
            }

            return Task.CompletedTask;
        }
    };
});

//CORS配置
var defaultCorsPolicy = "DefaultCorsPolicy";
var signalrCorsPolicy = "SignalrCorsPolicy";
builder.Services.AddCors(options =>
{
    options.AddPolicy(defaultCorsPolicy, policy =>
    {
        policy.WithOrigins("http://localhost:19999")
            .AllowAnyHeader()
            .AllowAnyMethod();
        // 注意：这个策略没有 .AllowCredentials()
    });
    // 创建一个具名的策略，专门用于需要凭据的 SignalR 连接
    options.AddPolicy(signalrCorsPolicy, policy =>
    {
        policy.WithOrigins("http://localhost:19999")
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials(); // 只有这里需要凭据
    });
});
var app = builder.Build();

//异常处理
app.UseExceptionHandler(_ => { });

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// 启用授权
app.UseHttpsRedirection();
//启用 WebSockets 中间件
app.UseWebSockets();
// 启用静态文件服务，默认服务 wwwroot 目录
app.UseStaticFiles();
// 处理路由
app.UseRouting();

//跨域
app.UseCors(defaultCorsPolicy);

app.UseAuthentication() // 认证：检查请求头中的 Token，确认你是谁
    .UseAuthorization(); // 授权：在你被确认身份后，检查你是否有权限访问这个资源

// 在这里启用 Controllers 路由映射
app.MapControllers();

app.MapHub<ChatHub>("/chatHub").RequireCors(signalrCorsPolicy);

// 启动应用，开始监听请求
app.Run();