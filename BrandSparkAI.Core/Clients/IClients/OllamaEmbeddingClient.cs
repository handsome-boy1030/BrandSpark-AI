// BrandSparkAI.Core.Clients.IClients/OllamaEmbeddingClient.cs

using System.Net.Http.Json;
using System.Text.Json; // 新增：为了使用 JsonSerializer
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MyAiChatApp.Common.Dto;
using MyAiChatApp.Common.Request;
using MyAiChatApp.Core.Option;

namespace MyAiChatApp.Core.Clients.IClients;

/**
 * 通用文本嵌入服务提供者接口
 */
public class OllamaEmbeddingClient : IEmbeddingOllama
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<OllamaEmbeddingClient> _logger;
    private readonly OllamaOptions _options;

    public OllamaEmbeddingClient(
        HttpClient httpClient,
        ILogger<OllamaEmbeddingClient> logger,
        IOptions<OllamaOptions> options,
        IOptions<EmbeddingSettings> embeddingSettings
    )
    {
        _httpClient = httpClient;
        _logger = logger;
        // 从 EmbeddingSettings 中提取 Ollama 配置
        _options = embeddingSettings.Value?.Ollama 
                   ?? throw new InvalidOperationException("EmbeddingSettings 中缺少 Ollama 的配置节。");

        if (string.IsNullOrEmpty(_options.ServiceUrl))
        {
            _logger.LogError("本地Ollama嵌入服务URL未配置。请检查appsettings.json中的 'OllamaOptions:ServiceUrl'。");
            throw new ArgumentNullException(nameof(_options.ServiceUrl), "本地Ollama嵌入服务URL未配置。");
        }

        // 保持您原有的 BaseAddress 设置
        _httpClient.BaseAddress = new Uri(_options.ServiceUrl);

        // 【新增】为 HttpClient 设置一个合理的超时时间
        _httpClient.Timeout = TimeSpan.FromSeconds(60); // 设置60秒超时
    }

    /**
     * 获取给定文本的嵌入向量
     */
    public async Task<float[]> GetEmbeddingAsync(string text, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return Array.Empty<float>();
        }

        var requestDto = new LocalEmbeddingRequest
        {
            Model = _options.EmbeddingModel,
            Prompt = text
        };

        try
        {
            // 增加日志，记录将要发送的JSON内容
            _logger.LogInformation($"正在向Ollama发送嵌入请求，文本长度: {text.Length}, 模型: {_options.EmbeddingModel}");
            _logger.LogTrace($"请求体 (序列化前): {JsonSerializer.Serialize(requestDto)}"); // 使用 Trace 级别记录详细内容

            var response = await _httpClient.PostAsJsonAsync("/api/embeddings", requestDto, cancellationToken);

            // 在抛出异常前，先记录失败的响应内容
            if (!response.IsSuccessStatusCode)
            {
                var errorContent = await response.Content.ReadAsStringAsync(cancellationToken);
                _logger.LogError($"Ollama服务返回失败状态码: {response.StatusCode}. 响应内容: {errorContent}");
            }

            response.EnsureSuccessStatusCode();

            // 读取响应体为字符串，用于日志记录，然后再反序列化
            var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);
            _logger.LogInformation($"收到Ollama响应: {responseBody}");

            if (string.IsNullOrWhiteSpace(responseBody))
            {
                _logger.LogWarning($"Ollama服务返回了空的响应体 for text: {text}");
                return Array.Empty<float>();
            }

            var responseDto = JsonSerializer.Deserialize<LocalEmbeddingResponseDto>(responseBody);

            if (responseDto?.Embedding != null && responseDto.Embedding.Any())
            {
                _logger.LogInformation($"成功从Ollama服务获取嵌入，维度: {responseDto.Embedding.Count}");
                return responseDto.Embedding.ToArray(); // 直接返回一维数组
            }

            _logger.LogWarning($"LocalEmbeddingClient: 从Ollama服务返回空或无效的嵌入数据 for text: {text}");
            return Array.Empty<float>();
        }
        catch (OperationCanceledException)
        {
            _logger.LogError($"调用Ollama服务超时或被取消。");
            throw;
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, $"LocalEmbeddingClient: 调用Ollama服务时网络请求错误: {ex.Message}");
            throw;
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, $"LocalEmbeddingClient: 从Ollama服务解析JSON响应失败。");
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"LocalEmbeddingClient: 调用Ollama服务时发生未知错误: {ex.Message}");
            throw;
        }
    }
}