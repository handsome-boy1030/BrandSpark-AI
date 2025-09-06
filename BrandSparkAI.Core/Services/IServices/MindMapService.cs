using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MyAiChatApp.Common.constant;
using MyAiChatApp.Common.Dto;
using MyAiChatApp.Common.Dto.ChatMessages;
using MyAiChatApp.Common.Dto.MindMapDtos;
using MyAiChatApp.Common.Entities;
using MyAiChatApp.Common.Exceptions;
using MyAiChatApp.Common.VO;
using MyAiChatApp.Core.Clients;
using MyAiChatApp.Core.config;
using MyAiChatApp.Core.Option;

namespace MyAiChatApp.Core.Services.IServices
{
    // 注入 IDeepSeekClient
    public class MindMapService(
        ApplicationDbContext db,
        IOllamaChatClient ollamaChatClient,
        IOptions<EmbeddingSettings> options,
        ILogger<MindMapService> logger,
        IOptions<EmbeddingSettings> embeddingSettings
    )
        : IMindMapService
    {
        //初始化
        private readonly OllamaOptions _ollamaOptions = embeddingSettings.Value?.Ollama
                                                        ?? throw new InvalidOperationException(
                                                            "Ollama configuration is missing in EmbeddingSettings.");

        /**
        *  获取思维导图列表
        */
        public async Task<List<MindMapSessionVo>> GetMindMapsAsync(long userId)
        {
            return await db.MindMapSessions
                .AsNoTracking()
                .Where(m => m.UserId == userId)
                .OrderByDescending(m => m.UpdateTime)
                .Select(m => new MindMapSessionVo
                {
                    Id = m.Id,
                    Title = m.Title,
                    CreateTime = m.CreateTime
                })
                .ToListAsync();
        }

        /**
        *  获取单个思维导图的完整详情
        */
        public async Task<MindMapDto> GetMindMapByIdAsync(long id, long userId)
        {
            var mindMap = await db.MindMapSessions
                .AsNoTracking()
                .FirstOrDefaultAsync(m => m.Id == id && m.UserId == userId);

            if (mindMap == null) return null;

            return new MindMapDto
            {
                Id = mindMap.Id,
                Title = mindMap.Title,
                MindMapDataJson = mindMap.MindMapDataJson
            };
        }

        /**
         * 创建思维导图
         */
        public async Task<MindMapDto> CreateMindMapAsync(MindMapDto mindMapDto, long userId)
        {
            var newMindMap = new MindMapSession
            {
                UserId = userId,
                Title = mindMapDto.Title ?? "未命名导图",
                MindMapDataJson = mindMapDto.MindMapDataJson ?? string.Empty,
                CreateTime = DateTime.UtcNow,
                UpdateTime = DateTime.UtcNow
            };

            db.MindMapSessions.Add(newMindMap);
            await db.SaveChangesAsync();

            mindMapDto.Id = newMindMap.Id;
            return mindMapDto;
        }

        /**
         * 修改思维导图
         */
        public async Task<bool> UpdateMindMapAsync(long id, MindMapDto mindMapDto, long userId)
        {
            var mindMapToUpdate = await db.MindMapSessions
                .FirstOrDefaultAsync(m => m.Id == id && m.UserId == userId);

            if (mindMapToUpdate == null) return false;

            mindMapToUpdate.Title = mindMapDto.Title ?? mindMapToUpdate.Title;
            mindMapToUpdate.MindMapDataJson = mindMapDto.MindMapDataJson ?? mindMapToUpdate.MindMapDataJson;
            mindMapToUpdate.UpdateTime = DateTime.UtcNow;

            await db.SaveChangesAsync();
            return true;
        }

        /**
           * 删除思维导图
           */
        public async Task<bool> DeleteMindMapAsync(long id, long userId)
        {
            var mindMapToDelete = await db.MindMapSessions
                .FirstOrDefaultAsync(m => m.Id == id && m.UserId == userId);

            if (mindMapToDelete == null) return false;

            db.MindMapSessions.Remove(mindMapToDelete);
            await db.SaveChangesAsync();
            return true;
        }

        /**
         * 根据文本生成思维导图
         */
        public async Task<MindMapDto> GenerateMindMapFromTextAsync(TextGenerationRequestDto request, long userId)
        {
            if (string.IsNullOrWhiteSpace(request.Text))
            {
                logger.LogWarning("生成思维导图请求文本为空。");
                return new MindMapDto { Title = "空内容导图", MindMapDataJson = "{}" };
            }

            var prompt = $@"你是一个专业的思维导图生成助手。请根据以下文本内容，将其概括并组织成一个思维导图的JSON结构。
思维导图应包含一个根节点和一个或多个子节点。每个节点必须包含 'id' (唯一字符串) 和 'topic' (节点文本) 字段。
子节点通过 'children' 数组嵌套在父节点中。
请确保输出仅包含符合jsMind库要求的JSON格式，不要有任何额外说明、前缀、或markdown代码块标记（如```json）。
根节点的id必须是'root'。
确保JSON结构中的'topic'字段是字符串。
meta字段中的name属性应是对整个思维导图内容的简洁概括，作为导图的标题。

示例输出格式:
{{
  ""meta"": {{
    ""name"": ""Generated Mind Map"",
    ""author"": ""AI Assistant"",
    ""version"": ""1.0""
  }},
  ""format"": ""node_tree"",
  ""data"": {{
    ""id"": ""root"",
    ""topic"": ""中心主题"",
    ""children"": [
      {{
        ""id"": ""node1"",
        ""topic"": ""子主题1"",
        ""children"": [
          {{
            ""id"": ""node1_1"",
            ""topic"": ""子子主题1.1""
          }},
          {{
            ""id"": ""node1_2"",
            ""topic"": ""子子主题1.2""
          }}
        ]
      }},
      {{
        ""id"": ""node2"",
        ""topic"": ""子主题2""
      }}
    ]
  }}
}}

请根据以下文本生成思维导图JSON:
---
{request.Text}
---
";

            var chatMessages = new List<ChatMessageDto>
            {
                new() { Role = RoleConstant.User, Content = prompt }
            };

            string? aiResponseJson = null;
            try
            {
                // 使用 OllamaChatClient 的流式方法并拼接完整结果
                var responseBuilder = new StringBuilder();
                if (_ollamaOptions.ChatModel != null)
                    await foreach (var chunk in ollamaChatClient.GetReplyStreamAsync(
                                       _ollamaOptions.ChatModel, // 直接使用聊天模型
                                       chatMessages,
                                       CancellationToken.None)) // 后台任务，通常不需要CancellationToken
                    {
                        responseBuilder.Append(chunk);
                    }

                aiResponseJson = responseBuilder.ToString();
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "调用 Ollama 生成思维导图JSON失败。");
                // 返回一个空的、可用的导图结构
                return new MindMapDto
                {
                    Title = "生成失败",
                    MindMapDataJson =
                        "{ \"meta\": { \"name\": \"生成失败\" }, \"format\": \"node_tree\", \"data\": { \"id\": \"root\", \"topic\": \"AI模型调用失败\" } }"
                };
            }

            if (string.IsNullOrWhiteSpace(aiResponseJson))
            {
                logger.LogWarning("Ollama 返回的思维导图JSON内容为空。");
                return new MindMapDto
                {
                    Title = "AI未返回内容",
                    MindMapDataJson =
                        "{ \"meta\": { \"name\": \"AI未返回内容\" }, \"format\": \"node_tree\", \"data\": { \"id\": \"root\", \"topic\": \"AI未返回有效内容\" } }"
                };
            }

            // 尝试解析 AI 返回的 JSON，并去除markdown代码块
            string cleanedJson = aiResponseJson;
            if (cleanedJson.StartsWith("```json") && cleanedJson.EndsWith("```"))
            {
                cleanedJson = cleanedJson.Substring(7, cleanedJson.Length - 10).Trim();
            }
            else if (cleanedJson.StartsWith("```") && cleanedJson.EndsWith("```"))
            {
                cleanedJson = cleanedJson.Substring(3, cleanedJson.Length - 6).Trim();
            }

            string finalTitle = null;
            try
            {
                // 尝试解析为 MindMapAiResponseRootDto 来提取 meta.name
                var aiResponseRoot = JsonSerializer.Deserialize<MindMapAiResponseRootDto>(cleanedJson);
                if (aiResponseRoot?.Meta?.Name != null)
                {
                    finalTitle = aiResponseRoot.Meta.Name.Trim();
                    logger.LogInformation("从AI生成的JSON中提取到标题: {Title}", finalTitle);
                }
            }
            catch (JsonException ex)
            {
                // 如果解析失败，说明不是预期的结构，日志记录但不中断流程
                logger.LogWarning(ex, "无法将AI返回的JSON解析为预期结构以提取标题。原始内容：{Content}", cleanedJson);
            }

            // 如果未能从JSON中提取到标题，或者提取到的标题为空，则使用SummarizeTextAsync生成
            if (string.IsNullOrWhiteSpace(finalTitle))
            {
                logger.LogInformation("未能从AI JSON中提取到标题，尝试使用SummarizeTextAsync生成标题。");
                // 确保 SummarizeTextAsync 能够处理长文本
                finalTitle =
                    (await ollamaChatClient.SummarizeTextAsync(request.Text, CancellationToken.None))!; // 最长50字标题
                if (string.IsNullOrWhiteSpace(finalTitle))
                {
                    // 最终回退：如果 SummarizeTextAsync 也失败，就用原始文本截取
                    finalTitle = request.Text.Length > 50 ? request.Text.Substring(0, 50) + "..." : request.Text;
                    logger.LogWarning("SummarizeTextAsync未能生成标题，回退到使用原始文本截取标题。");
                }
            }

            // 再次验证 cleanedJson 是否有效，因为我们只解析了部分，完整的验证仍需
            try
            {
                JsonDocument.Parse(cleanedJson); // 再次验证整个JSON的有效性
                logger.LogInformation("成功验证AI生成的思维导图JSON的完整性。");
            }
            catch (JsonException ex)
            {
                logger.LogError(ex, "AI生成的思维导图JSON格式无效，无法解析。原始内容：{Content}", cleanedJson);
                // 返回一个包含错误信息的默认思维导图，或者空导图
                return new MindMapDto
                {
                    Title = finalTitle ?? "错误导图", // 使用已尝试生成的标题或默认
                    MindMapDataJson = JsonSerializer.Serialize(new
                    {
                        meta = new { name = "Error Map", author = "AI", version = "1.0" }, format = "node_tree",
                        data = new
                        {
                            id = "root", topic = "错误: AI生成数据无效",
                            children = new[]
                            {
                                new { id = "err1", topic = ex.Message.Substring(0, Math.Min(ex.Message.Length, 100)) }
                            }
                        }
                    })
                };
            }

            // 创建新的思维导图实体并保存
            var newMindMap = new MindMapSession
            {
                UserId = userId,
                Title = finalTitle, // 使用AI生成的或SummarizeTextAsync生成的标题
                MindMapDataJson = cleanedJson, // 保存清理后的JSON
                CreateTime = DateTime.UtcNow,
                UpdateTime = DateTime.UtcNow
            };

            db.MindMapSessions.Add(newMindMap);
            await db.SaveChangesAsync();

            return new MindMapDto
            {
                Id = newMindMap.Id,
                Title = newMindMap.Title,
                MindMapDataJson = newMindMap.MindMapDataJson
            };
        }

        /**
                * 扩展思维导图节点
                */
        public async Task<MindMapDto?> ExpandMindMapNodeAsync(long mindMapId, NodeExpansionRequestDto request,
            long userId)
        {
            // 1. 验证用户和思维导图所有权
            var mindMapSession = await db.MindMapSessions
                .FirstOrDefaultAsync(m => m.Id == mindMapId && m.UserId == userId);

            if (mindMapSession == null)
            {
                logger.LogWarning("思维导图 {MindMapId} 不存在或用户 {UserId} 无权访问。", mindMapId, userId);
                return null;
            }

            // 2. 解析现有思维导图JSON
            MindMapAiResponseRootDto? currentMindMapStructure;
            try
            {
                currentMindMapStructure =
                    JsonSerializer.Deserialize<MindMapAiResponseRootDto>(mindMapSession.MindMapDataJson);
                if (currentMindMapStructure == null || currentMindMapStructure.Data == null)
                {
                    logger.LogError("思维导图 {MindMapId} JSON数据为空或格式不正确，或根节点缺失。", mindMapId);
                    return null;
                }
            }
            catch (JsonException ex)
            {
                logger.LogError(ex, "解析思维导图 {MindMapId} JSON失败。", mindMapId);
                return null;
            }

            // 3. 查找要扩展的节点
            var targetNode = FindNode(currentMindMapStructure.Data, request.NodeId);
            if (targetNode == null)
            {
                logger.LogWarning("在思维导图 {MindMapId} 中未找到ID为 {NodeId} 的节点。", mindMapId, request.NodeId);
                return null;
            }

            // 4. 构建发送给大模型的 Prompt
            var promptBuilder = new System.Text.StringBuilder();
            promptBuilder.AppendLine("你是一个严格遵守指令的JSON格式化工具。");
            promptBuilder.AppendLine("你的唯一任务是根据用户提供的主题，生成一个包含3到5个相关子主题的JSON字符串数组。");
            promptBuilder.AppendLine("**规则**：");
            promptBuilder.AppendLine("1. **必须**只输出一个JSON数组，例如：[\"主题A\", \"主题B\"]。");
            promptBuilder.AppendLine("2. **禁止**在JSON数组前后包含任何解释、注释、Markdown标记(```json)或任何其他文本。");
            promptBuilder.AppendLine("3. 每个子主题都**必须**是简洁的短语。");
            promptBuilder.AppendLine("---");

            // 提供上下文
            promptBuilder.AppendLine("现在，请为以下核心主题生成子主题：");
            promptBuilder.AppendLine($"核心主题: \"{request.NodeText}\"");
            if (!string.IsNullOrWhiteSpace(request.ParentNodeText) && request.ParentNodeText != request.RootNodeTopic)
            {
                promptBuilder.AppendLine($"它的父主题是: \"{request.ParentNodeText}\"");
            }

            if (!string.IsNullOrWhiteSpace(request.RootNodeTopic))
            {
                promptBuilder.AppendLine($"整个思维导图的根主题是: \"{request.RootNodeTopic}\"");
            }

            promptBuilder.AppendLine("---");

            // 最后的指令，引导AI思考并直接输出
            promptBuilder.AppendLine("请严格按照规则，直接输出JSON数组：");
            var prompt = promptBuilder.ToString();
            logger.LogInformation("向AI发送的扩展节点Prompt: \n{Prompt}", prompt);

            // 5. 调用 Ollama 客户端获取 AI 生成的子主题
            var chatMessages = new List<ChatMessageDto>
            {
                new() { Role = RoleConstant.User, Content = prompt }
            };

            string? aiResponseContent = null;
            try
            {
                // 使用 GetReplyStreamAsync 并拼接成完整字符串，来替代不存在的 GetStructuredJsonResponseAsync
                var responseBuilder = new StringBuilder();
                if (_ollamaOptions.ChatModel != null)
                    await foreach (var chunk in ollamaChatClient.GetReplyStreamAsync(
                                       _ollamaOptions.ChatModel, // 使用聊天模型
                                       chatMessages,
                                       CancellationToken.None))
                    {
                        responseBuilder.Append(chunk);
                    }

                aiResponseContent = responseBuilder.ToString();
            }
            catch (Exception ex)
            {
                // 日志消息也应更新
                logger.LogError(ex, "调用 Ollama 扩展节点失败。");
                return null;
            }

            if (string.IsNullOrWhiteSpace(aiResponseContent))
            {
                // 日志消息也应更新
                logger.LogWarning("Ollama 返回的子主题内容为空。");
                return null;
            }

            // 6. 解析 AI 返回的 JSON 数组
            List<string> newSubTopics;
            try
            {
                // 尝试去除markdown代码块标记
                string cleanedContent = aiResponseContent;
                if (cleanedContent.StartsWith("```json") && cleanedContent.EndsWith("```"))
                {
                    cleanedContent = cleanedContent.Substring(7, cleanedContent.Length - 10).Trim();
                }
                else if (cleanedContent.StartsWith("```") && cleanedContent.EndsWith("```"))
                {
                    cleanedContent = cleanedContent.Substring(3, cleanedContent.Length - 6).Trim();
                }

                newSubTopics = JsonSerializer.Deserialize<List<string>>(cleanedContent) ?? new List<string>();
                logger.LogInformation("成功解析AI生成的子主题: {SubTopics}", string.Join(", ", newSubTopics));
            }
            catch (JsonException ex)
            {
                logger.LogError(ex, "解析AI返回的子主题JSON失败。原始内容：{Content}", aiResponseContent);
                return null;
            }

            // 7. 将新子主题添加到思维导图结构中
            if (targetNode.children == null)
            {
                targetNode.children = new List<MindMapNode>();
            }

            foreach (var topic in newSubTopics)
            {
                if (!string.IsNullOrWhiteSpace(topic))
                {
                    targetNode.children.Add(new MindMapNode
                    {
                        id = Guid.NewGuid().ToString("N"), // 生成唯一的节点ID (无破折号)
                        topic = topic.Trim() // 去除前后空格
                    });
                }
            }

            // 8. 序列化更新后的思维导图JSON并保存
            // 确保序列化Options与前端一致，或者不需要特殊设置
            mindMapSession.MindMapDataJson = JsonSerializer.Serialize(currentMindMapStructure, new JsonSerializerOptions
            {
                DefaultIgnoreCondition =
                    System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull, // 写入null值时忽略
                WriteIndented = false, // 不带缩进，节省空间
                Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping // 防止中文被转义
            });
            mindMapSession.UpdateTime = DateTime.UtcNow; // 更新时间戳

            await db.SaveChangesAsync();

            return new MindMapDto
            {
                Id = mindMapSession.Id,
                Title = mindMapSession.Title,
                MindMapDataJson = mindMapSession.MindMapDataJson
            };
        }

        // --- 辅助方法：递归查找节点 ---
        private MindMapNode? FindNode(MindMapNode currentNode, string nodeId)
        {
            if (currentNode.id == nodeId)
            {
                return currentNode;
            }

            if (currentNode.children != null)
            {
                foreach (var child in currentNode.children)
                {
                    var found = FindNode(child, nodeId);
                    if (found != null)
                    {
                        return found;
                    }
                }
            }

            return null;
        }
    }
}