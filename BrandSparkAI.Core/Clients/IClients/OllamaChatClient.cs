using System.Net.Http.Json;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Options;
using MyAiChatApp.Common.constant;
using MyAiChatApp.Common.Dto.ChatMessages;
using MyAiChatApp.Common.Entities;
using MyAiChatApp.Core.Option;

namespace MyAiChatApp.Core.Clients.IClients;

public class OllamaChatClient(
    IHttpClientFactory httpClientFactory,
    IOptions<EmbeddingSettings> embeddingSettings
) : IOllamaChatClient
{
    private readonly OllamaOptions _ollamaOptions = embeddingSettings.Value.Ollama
                                                    ?? throw new ArgumentNullException(
                                                        nameof(embeddingSettings.Value.Ollama));

    public async IAsyncEnumerable<string> GetReplyStreamAsync(
        string modelName,
        List<ChatMessageDto> messages,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(_ollamaOptions.ServiceUrl))
        {
            yield return "错误：Ollama 服务地址未配置。";
            yield break;
        }

        var client = httpClientFactory.CreateClient();
        var endpoint = new Uri(new Uri(_ollamaOptions.ServiceUrl), "/api/chat");

        // 异步处理图片转换
        var formattedMessages = new List<object>();
        foreach (var m in messages)
        {
            List<String?>? imageBase64List = null;
            if (m.Role == RoleConstant.User && m.Images != null && m.Images.Any())
            {
                //使用Task.WhenAll 并下载和转换所有图片
                var conversionTasks = m.Images.Select(img => ConvertImageToBase64Async(img.Url!));
                var results = await Task.WhenAll(conversionTasks);
                imageBase64List = results.Where(b64 => b64 != null).ToList();
            }
            formattedMessages.Add(new
            {
                role = m.Role,
                content = m.Content,
                images = imageBase64List
            });
        }
        var requestPayload = new
        {
            model = modelName,
            messages = formattedMessages,
            stream = true
        };
        var request = new HttpRequestMessage(HttpMethod.Post, endpoint)
        {
            Content = JsonContent.Create(requestPayload)
        };

        using var response =
            await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            var errorContent = await response.Content.ReadAsStringAsync(cancellationToken);
            Console.WriteLine($"[Ollama API Error] Status: {response.StatusCode}, Content: {errorContent}");
            yield return $"错误：调用Ollama服务失败。状态码: {response.StatusCode}";
            yield break;
        }

        await using var responseStream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var reader = new StreamReader(responseStream);

        while (!reader.EndOfStream && !cancellationToken.IsCancellationRequested)
        {
            var line = await reader.ReadLineAsync(cancellationToken);
            if (string.IsNullOrWhiteSpace(line)) continue;
            string? contentChunk = null; // 在 try 块外部声明变量
            try
            {
                var jsonNode = JsonNode.Parse(line);
                contentChunk = jsonNode?["message"]?["content"]?.GetValue<string>();
            }
            catch (JsonException ex)
            {
                Console.WriteLine($"[JSON 解析警告] 无法解析流中的行: {line}. 错误: {ex.Message}");
            }

            if (contentChunk != null)
            {
                yield return contentChunk;
            }
        }
    }

    // --- 【2. 添加新方法的实现】---
    public async Task<string> SummarizeTextAsync(string textToSummarize, CancellationToken cancellationToken)
    {
        // 1. 创建用于总结的提示
        string promptForSummary = $"请将以下对话内容总结为一段简短的摘要，摘要内容应该少于200个token，只返回摘要本身，不要任何多余的解释：\n\n{textToSummarize}";

        var summaryMessages = new List<ChatMessageDto>
        {
            new() { Role = RoleConstant.User, Content = promptForSummary }
        };

        // 2. 复用流式方法并拼接结果
        var summaryBuilder = new StringBuilder();
        await foreach (var chunk in GetReplyStreamAsync(
                           _ollamaOptions.ChatModel!, // 使用通用的聊天模型进行总结
                           summaryMessages,
                           cancellationToken))
        {
            summaryBuilder.Append(chunk);
        }

        return summaryBuilder.ToString().Trim();
    }

    /**
     * 图片转换
     */
    private async Task<string?> ConvertImageToBase64Async(string imageUrl)
    {
        try
        {
            byte[] imageBytes;
            // 判断是网络URL还是本地相对路径
            if (Uri.TryCreate(imageUrl, UriKind.Absolute, out var uriResult) && (uriResult.Scheme == Uri.UriSchemeHttp || uriResult.Scheme == Uri.UriSchemeHttps))
            {
                // 是网络URL，使用HttpClient下载
                using var httpClient = httpClientFactory.CreateClient();
                imageBytes = await httpClient.GetByteArrayAsync(imageUrl);
            }
            else
            {
                // 是本地相对路径
                var webRootPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
                // imageUrl 可能已经是类似 /uploads/images/abc.png 的格式
                var fullPath = Path.Combine(webRootPath, imageUrl.TrimStart('/'));
                if (!File.Exists(fullPath))
                {
                    Console.WriteLine($"[图像转换错误] 本地文件未找到: {fullPath}");
                    return null;
                }
                imageBytes = await File.ReadAllBytesAsync(fullPath);
            }
            return Convert.ToBase64String(imageBytes);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[图像转换错误] 转换图片失败: {imageUrl}. 错误: {ex.Message}");
            return null;
        }
    }
}