using System.Runtime.CompilerServices;
using System.Text;
using DocumentFormat.OpenXml.Office2010.ExcelAc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using MyAiChatApp.Common.constant;
using MyAiChatApp.Common.Dto;
using MyAiChatApp.Common.Entities;
using MyAiChatApp.Common.VO;
using MyAiChatApp.Core.Clients;
using MyAiChatApp.Core.config;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using MyAiChatApp.Common.Dto.ChatMessages;
using MyAiChatApp.Common.utils;
using MyAiChatApp.Core.Option;
using Microsoft.Extensions.Options;

namespace MyAiChatApp.Core.Services.IServices;

// 注入数据库、AI客户端、分词器、Ollama嵌入客户端等
public class ChatService(
    ApplicationDbContext db,
    IServiceScopeFactory scopeFactory,
    ITokenizer tokenizer,
    IConfiguration configuration,
    IEmbeddingOllama embeddingOllama,
    IOllamaChatClient ollamaChatClient,
    IOptions<EmbeddingSettings> embeddingSettings
) : IChatService
{
    // --- 3. 在类体内部，初始化需要处理的字段 ---
    // 从主构造函数参数派生出我们需要的字段
    private readonly OllamaOptions _ollamaOptions = embeddingSettings.Value.Ollama
                                                    ?? throw new ArgumentNullException(
                                                        nameof(embeddingSettings.Value.Ollama),
                                                        "Ollama configuration is missing.");

    // 保留的最新消息数量，这些消息将不被总结，直接包含在上下文
    private const int MaxRecentMessagesToKeep = 15;

    // 分配给RAG上下文的最大Token数
    private const int MaxRagContextTokens = 1500; // 调整此值以控制RAG内容的长度

    private readonly int _maxModelContextTokens = configuration.GetValue<int>("DeepSeek:MaxModelContextTokens", 8192);

    // 定义系统提示信息
    private readonly ChatMessageDto _systemPromptChatMessage = new()
    {
        Role = RoleConstant.System,
        Content = "你是一个友好且乐于助人的AI助手。请以简洁明了的方式回答问题。确保你的回答逻辑连贯，并能理解之前的对话历史。"
    };

    /**
    * 询问AI (流式)
    */
    public async IAsyncEnumerable<string> GetAiReplyStreamAsync(ChatDto chatDto, long userId,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        ChatSession session;
        bool isNewSession = false;

        // 如果前端没有提供 SessionId，或者提供的是一个无效的ID (<=0)，则视为创建新会话
        if (chatDto.SessionId == null || chatDto.SessionId <= 0)
        {
            isNewSession = true;
            // 从用户的第一条消息中提取内容作为标题
            var firstUserMessageContent =
                chatDto.Messages?.LastOrDefault(m => m.Role == RoleConstant.User)?.Content ?? "新的对话";
            var title = firstUserMessageContent.Length > 50
                ? firstUserMessageContent.Substring(0, 50)
                : firstUserMessageContent;

            session = new ChatSession
            {
                UserId = userId,
                Title = title, // 使用一个临时标题
                CreateTime = DateTime.UtcNow,
                UpdateTime = DateTime.UtcNow
            };
            db.ChatSessions.Add(session);
            await db.SaveChangesAsync(cancellationToken); // 保存以获取 session.Id

            // 将新创建的会话ID写回DTO，以便后续逻辑统一使用
            chatDto.SessionId = session.Id;

            // 通过流返回新会话ID的特殊标记
            yield return $"[SESSION_ID:{session.Id}]";
        }
        else
        {
            // 1. 验证会话存在性
            session = (await db.ChatSessions.FirstOrDefaultAsync(s => s.Id == chatDto.SessionId && s.UserId == userId,
                cancellationToken))!;
            if (session == null)
            {
                yield return "会话不存在"; // 直接返回简单错误信息，避免敏感信息泄露
                yield break;
            }
        }

        // 一次性保存所有文件关联的更改
        await db.SaveChangesAsync(cancellationToken);

        // 2. 从前端ChatDto中获取用户当前发送的最新消息
        var currentUserMessage =
            chatDto.Messages?.LastOrDefault(m => m.Role!.Equals(RoleConstant.User, StringComparison.OrdinalIgnoreCase));

        // -- 新增逻辑：处理仅有文档，没有文本或图片的请求 --
        // 如果没有找到用户消息，或者用户消息内容为空，但请求中包含了文档ID
        if ((currentUserMessage == null || string.IsNullOrWhiteSpace(currentUserMessage.Content)) &&
            (chatDto.DocumentIds != null && chatDto.DocumentIds.Any()))
        {
            // 为这种情况生成一个默认的、通用的提问
            string defaultPrompt = "请帮我总结一下这个文档的核心内容。";

            if (currentUserMessage == null)
            {
                // 如果之前完全没有用户消息，创建一个新的
                currentUserMessage = new ChatMessageDto { Role = RoleConstant.User, Content = defaultPrompt };
                if (chatDto.Messages == null) chatDto.Messages = new List<ChatMessageDto>();
                chatDto.Messages.Add(currentUserMessage);
            }
            else
            {
                // 如果有用户消息但内容为空，则填充默认提问
                currentUserMessage.Content = defaultPrompt;
            }

            Console.WriteLine($"[INFO] 用户未提供文本，但上传了文档。已自动生成默认提问: '{defaultPrompt}'");
        }

        if (currentUserMessage == null) // 如果是仅有图片，没有文本的情况
        {
            if (chatDto.ImageIds != null && chatDto.ImageIds.Any())
            {
                currentUserMessage = new ChatMessageDto { Role = RoleConstant.User, Content = "" };
                if (chatDto.Messages == null) chatDto.Messages = new List<ChatMessageDto>();
                chatDto.Messages.Add(currentUserMessage);
            }
            else
            {
                // 此时，如果既没文档，也没图片，也没文本，才是真正的空请求
                yield return MessageConstant.RequestContentCannotBeEmpty;
                yield break;
            }
        }

        // 处理图片并附加到用户消息中 
        if (chatDto.ImageIds != null && chatDto.ImageIds.Any())
        {
            var imagesFromDb = await db.Images
                .Where(i => chatDto.ImageIds.Contains(i.Id) && i.UserId == userId)
                .ToListAsync(cancellationToken);

            if (imagesFromDb.Any())
            {
                currentUserMessage.Images = imagesFromDb.Select(img => new ImageDto
                {
                    Id = img.Id,
                    Url = img.Url
                }).ToList();
            }
        }

        // -- 修改后的内容检查逻辑 --
        // 现在检查是否有内容（文本、图片 或 文档ID）。
        // 只要有其中之一，就不是空请求。
        if (string.IsNullOrWhiteSpace(currentUserMessage.Content) &&
            (currentUserMessage.Images == null || !currentUserMessage.Images.Any()) &&
            (chatDto.DocumentIds == null || !chatDto.DocumentIds.Any())) // 加上对文档ID的检查
        {
            yield return MessageConstant.RequestContentCannotBeEmpty;
            yield break;
        }

        // 3. 从数据库中获取所有历史消息 (对于新会话，这里将返回空列表，这是正确的)
        var allHistoryEntities = await db.ChatMessages
            .Where(m => m.ChatSessionId == chatDto.SessionId && m.UserId == userId)
            .OrderBy(m => m.CreateTime) // 确保按时间升序
            .ToListAsync(cancellationToken);

        // 4. 构建发送给大模型的完整上下文消息列表
        var messagesForAi = new List<ChatMessageDto>();
        messagesForAi.Add(_systemPromptChatMessage); // 首先添加系统提示

        // 5. 计算当前上下文已占用的Token数 (系统提示)
        int currentContextTokens = tokenizer.CountTokens(_systemPromptChatMessage);

        // 6. 为 RAG 内容生成并添加上下文
        float[]? userPromptEmbedding = null;


        // 6. 为 RAG 内容生成并添加上下文
        // 只有当有文档ID AND 用户消息内容不为空时，才进行嵌入操作
        if (chatDto.DocumentIds != null && chatDto.DocumentIds.Any() &&
            !string.IsNullOrWhiteSpace(currentUserMessage.Content))
        {
            userPromptEmbedding =
                await embeddingOllama.GetEmbeddingAsync(currentUserMessage.Content, cancellationToken);

            // 接下来是原来的 RAG 文档检索和上下文构建逻辑，现在可以放心地使用 userPromptEmbedding
            var documentChunks = await db.DocumentChunks
                .Where(dc => chatDto.DocumentIds.Contains(dc.DocumentId))
                .ToListAsync(cancellationToken);

            // 确保 userPromptEmbedding 不为 null，因为前面已经有检查了，这里是双重保障
            if (userPromptEmbedding != null)
            {
                var rankedChunks = documentChunks
                    .Where(dc => dc.Embedding != null && dc.Embedding.Length > 0)
                    .Select(dc => new
                    {
                        Chunk = dc,
                        Similarity = EmbeddingUtils.CosineSimilarity(userPromptEmbedding, dc.Embedding)
                    })
                    .OrderByDescending(x => x.Similarity) // 按相似度降序排列
                    .ToList();

                var relevantDocumentContext = new StringBuilder();
                int currentRagTokens = 0;

                foreach (var rankedChunk in rankedChunks)
                {
                    var chunkContent = rankedChunk.Chunk.Content;
                    int chunkTokens = tokenizer.CountTokens(chunkContent);
                    if (currentRagTokens + chunkTokens <= MaxRagContextTokens)
                    {
                        relevantDocumentContext.AppendLine(chunkContent);
                        currentRagTokens += chunkTokens;
                    }
                    else
                    {
                        break;
                    }
                }

                if (relevantDocumentContext.Length > 0)
                {
                    var ragMessageContent =
                        $"以下是从相关文档中检索到的信息，请参考这些信息来回答问题：\n{relevantDocumentContext.ToString().Trim()}";
                    var ragMessage = new ChatMessageDto
                    {
                        Role = RoleConstant.System,
                        Content = ragMessageContent
                    };
                    messagesForAi.Add(ragMessage);
                    currentContextTokens += tokenizer.CountTokens(ragMessage);
                    Console.WriteLine($"[RAG] 添加了 {currentRagTokens} 个Token的文档上下文。");
                }
            }
        }

        // 7. 预留给当前用户消息的Token数 (计算其潜在大小)
        int currentUserMessageTokens = tokenizer.CountTokens(currentUserMessage);
        // 为图片增加额外的Token开销
        const int tokensPerImage = 100; // Ollama LLaVA模型中图片大概占用的Token量，可能需要根据实际调整
        if (currentUserMessage.Images != null && currentUserMessage.Images.Any())
        {
            currentUserMessageTokens += currentUserMessage.Images.Count * tokensPerImage;
        }

        // 8. 定义一个Token缓冲值，以应对模型实际处理可能比Tokenizer计算略多Token的情况，或模型自身的固定开销
        const int tokenBuffer = 100;

        // 9. 计算剩余可用于历史消息的Token数 (RAG内容已经加入，所以这里减去的是RAG之后的剩余空间)
        int availableTokensForHistory =
            _maxModelContextTokens - currentContextTokens - currentUserMessageTokens - tokenBuffer;

        // 10. 分割历史消息：最新的 MaxRecentMessagesToKeep 条消息不总结，其余的进行总结
        List<ChatMessage> messagesToSummarize; // 最新的信息
        List<ChatMessage> recentHistoryEntities; // 数据库的历史信息

        if (allHistoryEntities.Count > MaxRecentMessagesToKeep)
        {
            messagesToSummarize = allHistoryEntities.Take(allHistoryEntities.Count - MaxRecentMessagesToKeep).ToList();
            recentHistoryEntities =
                allHistoryEntities.Skip(allHistoryEntities.Count - MaxRecentMessagesToKeep).ToList();
        }
        else
        {
            messagesToSummarize = new List<ChatMessage>(); // 无需总结
            recentHistoryEntities = allHistoryEntities; // 所有历史消息都视为最近消息
        }

        // 11. 如果有需要总结的消息，则进行总结并添加到上下文
        if (messagesToSummarize.Any())
        {
            var sb = new StringBuilder();
            foreach (var msg in messagesToSummarize)
            {
                sb.AppendLine($"{msg.Role}: {msg.Content}");
            }

            var textToSummarize = sb.ToString().Trim();
            try
            {
                // 总结成200个Token，这个长度需要根据实际情况调整，以免总结本身过长
                string? summary = await ollamaChatClient.SummarizeTextAsync(textToSummarize, cancellationToken);
                if (!string.IsNullOrWhiteSpace(summary))
                {
                    var summaryMessage = new ChatMessageDto
                    {
                        Role = RoleConstant.System, // 总结作为系统消息
                        Content = $"以下是之前的对话摘要：{summary}"
                    };
                    int summaryTokens = tokenizer.CountTokens(summaryMessage);

                    // 检查总结后的消息是否会超出可用Token，如果超出则不添加
                    if (currentContextTokens + summaryTokens <=
                        _maxModelContextTokens - currentUserMessageTokens - tokenBuffer)
                    {
                        messagesForAi.Add(summaryMessage);
                        currentContextTokens += summaryTokens; // 更新已用Token数
                        availableTokensForHistory -= summaryTokens;
                    }
                    else
                    {
                        Console.WriteLine($"[警告] 会话 {chatDto.SessionId} 总结消息过长或上下文空间不足，未添加到上下文。");
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[AI总结错误] 会话 {chatDto.SessionId} 总结失败: {ex.Message}");
            }
        }

        // 12. 将最近的历史消息添加到上下文 (按Token预算添加)
        foreach (var msgEntity in recentHistoryEntities)
        {
            var messageDto = new ChatMessageDto { Role = msgEntity.Role, Content = msgEntity.Content };
            int msgTokens = tokenizer.CountTokens(messageDto);

            if (currentContextTokens + msgTokens <= _maxModelContextTokens - currentUserMessageTokens - tokenBuffer)
            {
                messagesForAi.Add(messageDto);
                currentContextTokens += msgTokens; // 更新已用Token数
            }
            else
            {
                Console.WriteLine($"[警告] 会话 {chatDto.SessionId} 最近消息上下文超出Token限制，已截断。");
                break; // 超出限制，停止添加
            }
        }

        // 13. 最后添加用户当前消息
        messagesForAi.Add(currentUserMessage);
        var logger = scopeFactory.CreateScope().ServiceProvider.GetRequiredService<ILogger<ChatService>>();
        var fullReply = new StringBuilder(); // 用于拼接完整回复以存入数据库

        // 14.以下调用 IOllamaChatClient 的最终逻辑
        string modelToUse;
        if (currentUserMessage.Images != null && currentUserMessage.Images.Any())
        {
            modelToUse = _ollamaOptions.VisionModel!;
            logger.LogInformation($"检测到图片，将使用本地视觉模型 ({modelToUse})。会话ID: {chatDto.SessionId}");
        }
        else
        {
            modelToUse = _ollamaOptions.ChatModel!;
            logger.LogInformation($"无图片，将使用本地聊天模型 ({modelToUse})。会话ID: {chatDto.SessionId}");
        }

        if (string.IsNullOrEmpty(modelToUse))
        {
            var errorMessage = "错误：对应的Ollama模型 (VisionModel或ChatModel) 未配置。";
            logger.LogError(errorMessage);
            yield return errorMessage;
            yield break;
        }

        // 直接调用注入的客户端
        await foreach (var chunk in ollamaChatClient.GetReplyStreamAsync(modelToUse, messagesForAi, cancellationToken)
                           .WithCancellation(cancellationToken))
        {
            fullReply.Append(chunk);
            yield return chunk;
        }

          // 15. 流结束后，将完整的对话保存到数据库
        var finalReply = fullReply.ToString();
        if (!string.IsNullOrWhiteSpace(finalReply) ||
            (currentUserMessage.Images != null && currentUserMessage.Images.Any()))
        {
            // 1. 获取要关联的图片
            List<Image> imagesToAssociate = new List<Image>();
            if (chatDto.ImageIds != null && chatDto.ImageIds.Any())
            {
                imagesToAssociate = await db.Images
                    .Where(i => chatDto.ImageIds.Contains(i.Id) && i.UserId == userId)
                    .ToListAsync(cancellationToken);
            }

            // 2. 获取要关联的文档
            List<Document> documentsToAssociate = new List<Document>();
            if (chatDto.DocumentIds != null && chatDto.DocumentIds.Any())
            {
                documentsToAssociate = await db.Documents
                    .Where(d => chatDto.DocumentIds.Contains(d.Id) && d.UserId == userId)
                    .ToListAsync(cancellationToken);
            }

            // 3. 创建用户消息实体
            var userMessageEntity = new ChatMessage
            {
                Role = RoleConstant.User,
                ChatSessionId = chatDto.SessionId.Value,
                Content = currentUserMessage.Content,
                CreateTime = DateTime.UtcNow,
                UpdateTime = DateTime.UtcNow,
                UserId = userId,
                Images = imagesToAssociate,
                Documents = documentsToAssociate
            };
            db.ChatMessages.Add(userMessageEntity);
            
            // 4. 创建AI消息实体
            if (!string.IsNullOrWhiteSpace(finalReply))
            {
                var assistantMessageEntity = new ChatMessage
                {
                    Role = RoleConstant.Ai,
                    ChatSessionId = chatDto.SessionId.Value,
                    Content = finalReply,
                    CreateTime = DateTime.UtcNow,
                    UpdateTime = DateTime.UtcNow,
                    UserId = userId
                };
                db.ChatMessages.Add(assistantMessageEntity);
            }

            // 5. 更新会话时间并生成标题
            session.UpdateTime = DateTime.UtcNow;
            if (isNewSession)
            {
                _ = GenerateAndSaveTitleAsync(session.Id, userId, currentUserMessage.Content!);
            }

            // 6. 一次性将所有更改保存到数据库
            await db.SaveChangesAsync(cancellationToken);
        }
    }

    /**
     * 查询聊天记录
     */
    public async Task<List<ChatMessageVo>> GetHistoryAsync(long sessionId, long userId)
    {
        // 验证该会话是否属于当前用户，防止越权访问
        var sessionExists = await db.ChatSessions.AnyAsync(s => s.Id == sessionId && s.UserId == userId);
        if (!sessionExists)
        {
            return new List<ChatMessageVo>();
        }

        var historyEntities = await db.ChatMessages
            .Include(m => m.Images)
            .Where(m => m.UserId == userId && m.ChatSessionId == sessionId)
            .OrderBy(m => m.CreateTime)
            .ToListAsync();
        //使用LINQ 的 Select 方法将实体列表映射到 Vo 列表
        var historyVOs = historyEntities.Select(entity => new ChatMessageVo
        {
            Role = entity.Role,
            Content = entity.Content,
            CreateTime = entity.CreateTime.ToString("yyyy-MM-dd HH:mm:ss"),
            Images = entity.Images?.Select(img => new ImageVo()
            {
                Id = img.Id,
                FileName = img.FileName,
                Url = $"/images/view/{img.Id}",
                FileSize = img.FileSize,
                UpdateTime = img.UpdateTime.ToString("yyyy-MM-dd HH:mm:ss"),
            }).ToList()
        }).ToList();
        return historyVOs;
    }

    /**
    * 对话列表
    */
    public async Task<List<ChatSessionVo>> GetChatSessionsAsync(long userId)
    {
        var chatSessionVos = await db.ChatSessions
            .AsNoTracking()
            .Where(s => s.UserId == userId)
            .OrderByDescending(s => s.UpdateTime)
            .Select(s => new ChatSessionVo
            {
                Id = s.Id,
                Title = s.Title,
                CreateTime = s.CreateTime,
            }).ToListAsync();
        return chatSessionVos;
    }

    /**
     * 创建新的对话
     */
    public async Task<ChatSessionVo> CreateNewSessionAsync(long userId, string title)
    {
        var chatSession = new ChatSession
        {
            UserId = userId,
            Title = title,
            CreateTime = DateTime.UtcNow,
            UpdateTime = DateTime.UtcNow
        };
        db.ChatSessions.Add(chatSession);
        await db.SaveChangesAsync();

        return new ChatSessionVo
        {
            Id = chatSession.Id,
            Title = chatSession.Title,
            CreateTime = chatSession.CreateTime,
        };
    }

    /**
    * 删除对话
    */
    public async Task<bool> DeleteSessionAsync(long sessionId, long userId)
    {
        // 1. 查找会话，并验证所有权
        var sessionToDelete = await db.ChatSessions
            .FirstOrDefaultAsync(s => s.Id == sessionId && s.UserId == userId);
        if (sessionToDelete == null)
        {
            return false;
        }

        // 2. 查找并删除与该会话关联的所有消息
        var messagesToDelete = await db.ChatMessages.Where(m => m.ChatSessionId == sessionId)
            .ToListAsync();
        if (messagesToDelete.Any())
        {
            db.ChatMessages.RemoveRange(messagesToDelete);
        }

        // 3. 删除会话本身
        db.ChatSessions.RemoveRange(sessionToDelete);
        var saveChangesAsync = await db.SaveChangesAsync();
        return saveChangesAsync > 0;
    }

    /**
     * 修改对话标题
     */
    public async Task<bool> UpdateSessionTitleAsync(UpdateSessionDto? updateSessionDto, long sessionId, long userId)
    {
        var sessionToUpdate = await db.ChatSessions.FirstOrDefaultAsync(s => s.Id == sessionId && s.UserId == userId);
        if (sessionToUpdate == null)
        {
            return false;
        }

        sessionToUpdate.Title = updateSessionDto?.Title;
        db.ChatSessions.Update(sessionToUpdate);
        await db.SaveChangesAsync();
        return true;
    }

    /**
     * 自动生成并保存会话标题的
     * @param sessionId 要更新的会话ID
     * @param userId 用户ID，用于安全检查
     * @param userPrompt 用于生成标题的用户提问内容
     */
    private async Task GenerateAndSaveTitleAsync(long sessionId, long userId, string userPrompt)
    {
        // 这个 try-catch 块至关重要
        try
        {
            // 1. 创建一个完全独立的、新的依赖注入作用域。
            // 这个 using 确保了任务结束后，所有在这个作用域内创建的服务都会被正确释放。
            await using var scope = scopeFactory.CreateAsyncScope();

            // 2. 从这个新的作用域中，解析出任务所需的所有服务实例。
            //    不要使用任何从构造函数注入的字段（如 this.db 或 this.hubContext）。
            var scopedDbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var scopedHubContext = scope.ServiceProvider.GetRequiredService<IHubContext<ChatHub>>();
            var scopedOllamaChatClient = scope.ServiceProvider.GetRequiredService<IOllamaChatClient>();

            if (string.IsNullOrWhiteSpace(userPrompt))
            {
                userPrompt = "新的对话"; // 提供一个默认值
            }

            string promptForTitle = $@"
            你是一个标题生成专家。
            请根据以下这段对话的开端，生成一个不超过10个字的、简洁且能概括核心内容的标题。
            **规则**：
            1. **必须**只返回标题文本本身。
            2. **禁止**包含任何多余的解释、标点符号（如引号）、或反问。
            
            ---
            对话开端: ""{userPrompt}""
            ---
            
            请直接输出标题：";
            var titleMessages = new List<ChatMessageDto>
            {
                new() { Role = RoleConstant.User, Content = promptForTitle }
            };
            var generatedTitleBuilder = new StringBuilder();

            // 使用解析出的客户端进行调用
            await foreach (var chunk in scopedOllamaChatClient.GetReplyStreamAsync(_ollamaOptions.ChatModel!,
                               titleMessages, CancellationToken.None))
            {
                generatedTitleBuilder.Append(chunk);
            }

            string generatedTitle = generatedTitleBuilder.ToString().Trim().Replace("\"", "");

            // 3. 执行业务逻辑
            if (string.IsNullOrWhiteSpace(generatedTitle))
            {
                Console.WriteLine($"[后台任务] AI未能为会话 {sessionId} 生成有效标题。");
                return;
            }

            var sessionToUpdate = await scopedDbContext.ChatSessions
                .FirstOrDefaultAsync(s => s.Id == sessionId && s.UserId == userId);

            if (sessionToUpdate != null)
            {
                sessionToUpdate.Title = generatedTitle;
                await scopedDbContext.SaveChangesAsync();
                Console.WriteLine($"[后台任务] 会话 {sessionId} 的标题已成功更新为: '{generatedTitle}'");

                // 4. 使用从新作用域中解析出来的 scopedHubContext 来发送消息。
                await scopedHubContext.Clients
                    .Group($"user_{userId}")
                    .SendAsync("SessionTitleUpdated", new { id = sessionId, title = generatedTitle });

                // 添加这句日志，以确认发送操作被调用
                Console.WriteLine($"[后台任务] 已通过新作用域的 HubContext 向用户 {userId} 发送通知。");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[后台任务] 为会话 {sessionId} 生成标题时发生严重错误: {ex.ToString()}");
        }
    }
}