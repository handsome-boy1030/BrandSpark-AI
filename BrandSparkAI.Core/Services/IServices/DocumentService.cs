using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using MyAiChatApp.Common.constant;
using MyAiChatApp.Common.Dto;
using MyAiChatApp.Common.Entities;
using MyAiChatApp.Common.utils;
using MyAiChatApp.Common.VO;
using MyAiChatApp.Core.Clients;
using MyAiChatApp.Core.config;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.DependencyInjection;
using MyAiChatApp.Common.Status;

namespace MyAiChatApp.Core.Services.IServices;

public class DocumentService(
    ApplicationDbContext db,
    IEmbeddingOllama embeddingOllama,
    ILogger<DocumentService> logger,
    IHubContext<ChatHub> hubContext,
    IServiceScopeFactory scopeFactory,
    IWebHostEnvironment env,
    IOssService ossService
) : IDocumentService
{
    // 配置：文本分割的最小字符数和重叠字符数
    private const int ChunkMinLength = 256;
    private const int ChunkOverlap = 50;

    /**
     * 上传文件
     */
    public async Task<DocumentVo> UploadAndProcessDocumentAsync(DocumentUploadDto documentDto, long userId,
        CancellationToken cancellationToken)
    {
        if (documentDto == null || documentDto.File == null || documentDto.File.Length == 0)
        {
            logger.LogWarning("文档上传请求无效：文件对象为 null 或文件长度为 0。用户ID: {UserId}", userId);
            throw new ArgumentException(MessageConstant.FileNotSelected);
        }

        // 简单文件大小限制
        if (documentDto.File.Length > 50 * 1024 * 1024) // 50MB
        {
            throw new ArgumentException(string.Format(MessageConstant.FileTooLarge, 50));
        }

        // 简单文件类型限制
        var allowedTypes = new[]
        {
            "application/pdf",
            "text/plain",
            "application/msword", //.doc
            "application/vnd.openxmlformats-officedocument.wordprocessingml.document", // .docx
            "application/vnd.ms-excel", // .xls
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet" // .xlsx
        };
        if (!allowedTypes.Contains(documentDto.File.ContentType))
        {
            throw new ArgumentException(MessageConstant.FileTypeNotAllowed);
        }

        //上传到OSS
        var fileExtension = Path.GetExtension(documentDto.File.FileName);
        var storedFileName = $"{Guid.NewGuid()}{fileExtension}";
        var objectName = $"documents/{storedFileName}"; // OSS中的路径

        string fileUrl;
        await using (var stream = documentDto.File.OpenReadStream())
        {
            fileUrl = await ossService.UploadAsync(objectName, stream);
        }

        //插入数据库
        var document = new Document
        {
            UserId = userId,
            FileName = documentDto.File.FileName,
            Title = Path.GetFileNameWithoutExtension(documentDto.File.FileName),
            FilePath = objectName,
            Url = fileUrl,
            MimeType = documentDto.File.ContentType,
            FileSize = documentDto.File.Length,
            Description = documentDto.Description,
            UpdateTime = DateTime.UtcNow,
            IsKnowledge = documentDto.IsKnowledgeArticle,
            Status = "Processing" // 初始状态
        };

        db.Documents.Add(document);
        await db.SaveChangesAsync(cancellationToken); // 先保存文档信息，获取ID

        // --- 通过 WebSocket 通知前端：文件已上传，正在等待处理 ---
        await hubContext.Clients.Group($"user_{userId}").SendAsync("DocumentProcessingStatus", new
        {
            documentId = document.Id,
            fileName = document.FileName,
            status = "uploaded",
            message = "文件已上传，正在准备处理。",
            progress = 5 // 初始进度
        }, cancellationToken);
        // 启动一个后台任务处理文件解析、分割和嵌入生成
        // 使用 _ = Task.Run(...) 启用 Fire-and-Forget 模式
        // 在 DocumentService.cs 的 UploadAndProcessDocumentAsync 方法中
        _ = Task.Run(async () =>
        {
            // 在后台任务中创建新的服务作用域
            await using var scope = scopeFactory.CreateAsyncScope();
            var scopedDb = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var scopedEmbeddingProvider = scope.ServiceProvider.GetRequiredService<IEmbeddingOllama>();
            var scopedLogger = scope.ServiceProvider.GetRequiredService<ILogger<DocumentService>>();
            var scopedHubContext = scope.ServiceProvider.GetRequiredService<IHubContext<ChatHub>>();
            // 【1. 新增】在后台任务中获取 IOssService
            var scopedOssService = scope.ServiceProvider.GetRequiredService<IOssService>();

            var currentDocument = await scopedDb.Documents.FindAsync(document.Id);
            if (currentDocument == null)
            {
                scopedLogger.LogError("[后台任务] 文档 {DocumentId} 在开始处理时未找到。", document.Id);
                return;
            }

            try
            {
                // --- 步骤 1: 从OSS下载并解析文件 ---
                await scopedHubContext.Clients.Group($"user_{userId}").SendAsync("DocumentProcessingStatus", new
                {
                    documentId = currentDocument.Id,
                    fileName = currentDocument.FileName,
                    status = DocumentStatus.Processing,
                    message = "正在解析文件内容...",
                    progress = 20,
                }, cancellationToken);
                string fullText;
                try
                {
                    // 先从OSS下载文件流。currentDocument.FilePath 存储的是 objectName。
                    await using var fileStream = await scopedOssService.DownloadStreamAsync(currentDocument.FilePath);

                    // 【关键】调用新的、基于Stream的 ParseFileContentAsync 方法
                    fullText = await DocumentUtils.ParseFileContentAsync(fileStream, currentDocument.MimeType,
                        scopedLogger, cancellationToken);
                }
                catch (Exception ex)
                {
                    scopedLogger.LogError(ex, "从OSS下载或解析文件 {ObjectName} 时失败。", currentDocument.FilePath);
                    throw new InvalidOperationException("无法从云端存储中解析文件内容。");
                }

                if (string.IsNullOrWhiteSpace(fullText))
                {
                    throw new InvalidOperationException("从文件中未能解析出任何文本内容。");
                }

                // --- 步骤 2: 分割文本 ---
                await scopedHubContext.Clients.Group($"user_{userId}").SendAsync("DocumentProcessingStatus", new
                {
                    documentId = currentDocument.Id,
                    fileName = currentDocument.FileName,
                    status = DocumentStatus.Processing, // 状态仍是 Processing
                    message = "正在分割文本...",
                    progress = 40
                }, cancellationToken);

                var chunks = DocumentUtils.SplitTextIntoChunks(fullText, ChunkMinLength, ChunkOverlap);
                if (!chunks.Any())
                {
                    throw new InvalidOperationException("未能将文本分割成有效的片段。");
                }

                // --- 步骤 3: 生成并保存嵌入 ---
                var chunkCount = chunks.Count;
                var savedChunks = new List<DocumentChunk>();
                for (int i = 0; i < chunkCount; i++)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    var chunkContent = chunks[i];

                    // 更新嵌入进度
                    int currentProgress = 40 + (int)((double)(i + 1) / chunkCount * 55);
                    if (currentProgress > 95) currentProgress = 95;
                    await scopedHubContext.Clients.Group($"user_{userId}").SendAsync("DocumentProcessingStatus", new
                    {
                        documentId = currentDocument.Id,
                        fileName = currentDocument.FileName,
                        status = DocumentStatus.Processing, // 状态仍是 Processing
                        message = $"正在生成嵌入向量 ({i + 1}/{chunkCount})...",
                        progress = currentProgress
                    }, cancellationToken);

                    var embedding = await scopedEmbeddingProvider.GetEmbeddingAsync(chunkContent, cancellationToken);
                    if (embedding != null && embedding.Length > 0)
                    {
                        savedChunks.Add(new DocumentChunk
                        {
                            DocumentId = currentDocument.Id,
                            ChunkIndex = i,
                            Content = chunkContent,
                            Embedding = embedding
                        });
                    }
                    else
                    {
                        scopedLogger.LogWarning("[后台任务] 未能为文档 {DocumentId} 的片段 {ChunkIndex} 生成嵌入。", currentDocument.Id,
                            i);
                    }
                }

                if (!savedChunks.Any())
                {
                    throw new InvalidOperationException("未能为文档的任何片段成功生成嵌入向量。");
                }

                scopedDb.DocumentChunks.AddRange(savedChunks);

                // --- 步骤 4: 最终成功处理 ---
                // 只有在所有步骤都成功后，才将状态设置为 Active
                currentDocument.Status = DocumentStatus.Active;
                await scopedDb.SaveChangesAsync(cancellationToken); // 保存所有更改（Chunks 和 Document Status）

                // 发送最终的成功通知
                await scopedHubContext.Clients.Group($"user_{userId}").SendAsync("DocumentProcessingStatus", new
                {
                    documentId = currentDocument.Id,
                    fileName = currentDocument.FileName,
                    status = DocumentStatus.Active, // 最终状态
                    message = "文档处理完成，已可用于知识问答。",
                    progress = 100
                }, cancellationToken);

                scopedLogger.LogInformation("[后台任务] 文档 '{FileName}' (ID: {DocumentId}) 已成功处理并激活。",
                    currentDocument.FileName, currentDocument.Id);
            }
            catch (OperationCanceledException)
            {
                scopedLogger.LogWarning("[后台任务] 文档 {DocumentId} 的处理被用户取消。", document.Id);
                // 你可以选择不更新状态，或者设置一个 "Cancelled" 状态
                await DeleteDocumentFromDbAndDisk(scopedDb, scopedLogger, currentDocument);
            }
            catch (Exception ex)
            {
                scopedLogger.LogError(ex, "[后台任务] 处理文档 {DocumentId} 时发生严重错误。", document.Id);

                // 只有在发生异常时，才将状态更新为 Failed
                if (currentDocument != null)
                {
                    currentDocument.Status = DocumentStatus.Failed;
                    await scopedDb.SaveChangesAsync(CancellationToken.None); // 在catch块中，使用无取消的token保存状态
                }

                // 发送最终的失败通知
                await scopedHubContext.Clients.Group($"user_{userId}").SendAsync("DocumentProcessingStatus", new
                {
                    documentId = document.Id,
                    fileName = document.FileName,
                    status = DocumentStatus.Failed, // 最终状态
                    message = $"处理失败: {ex.Message}",
                    progress = 0
                }, CancellationToken.None);

                // 失败后可以选择是否删除文件，暂时注释掉，以便调试
                // await DeleteDocumentFromDbAndDisk(scopedDb, scopedLogger, currentDocument);
            }
        }, cancellationToken);

        return new DocumentVo
        {
            Id = document.Id,
            FileName = document.FileName,
            UpdateTime = document.UpdateTime.ToString("yyyy-MM-dd HH:mm:ss"),
        };
    }

    /**
     * 获取用户上传文件
     */
    public async Task<List<DocumentVo>> GetUserDocumentsAsync(long userId)
    {
        var documentVos = await db.Documents
            .AsNoTracking()
            .Where(d => d.UserId == userId)
            .OrderByDescending(d => d.UpdateTime)
            .Select(d => new DocumentVo
            {
                Id = d.Id,
                FileName = d.FileName!,
                Description = d.Description,
                UpdateTime = d.UpdateTime.ToString("yyyy-MM-dd HH:mm:ss"),
                FileSize = d.FileSize
            })
            .ToListAsync();

        return documentVos;
    }

    /**
     * 删除文档
     */
    public async Task<bool> DeleteDocumentAsync(long documentId, long userId)
    {
        var document = await db.Documents.FirstOrDefaultAsync(d => d.Id == documentId && d.UserId == userId);
        if (document == null)
        {
            return false; // 文档不存在或不属于该用户
        }

        // 统一删除逻辑
        await DeleteDocumentFromDbAndDisk(db, logger, document);

        return true; // 如果到达这里，表示删除操作成功（至少数据库记录和文件已被尝试删除）
    }

    /**
    * 获取指定会话的文档
    */
    public async Task<List<DocumentVo>> GetDocumentsForSessionAsync(long sessionId, long userId)
    {
        var documentVo = await db.Documents
            .AsNoTracking()
            .Where(x => x.ChatSessionId == sessionId && x.UserId == userId)
            .Select(s => new DocumentVo
            {
                Id = s.Id,
                FileName = s.FileName!,
                Description = s.Description,
                UpdateTime = s.UpdateTime.ToString("yyyy-MM-dd HH:mm:ss"),
                FileSize = s.FileSize
            })
            .ToListAsync();

        return documentVo;
    }

    /**
     * 获取文档内容以供预览或下载
     */
    public async Task<(Stream Stream, string ContentType, string FileName)> GetDocumentContentAsync(long documentId,
        long userId)
    {
        // 1. 从数据库中查找文档，并确保是当前用户的文档
        var document = await db.Documents
            .AsNoTracking() // 只读查询，不跟踪实体
            .FirstOrDefaultAsync(d => d.Id == documentId && d.UserId == userId);
        if (document == null)
        {
            logger.LogWarning("用户 {UserId} 尝试访问不存在或无权访问的文档 {DocumentId}", userId, documentId);
            throw new FileNotFoundException(MessageConstant.DocumentNotFoundOrUnauthorized);
        }

        // 2. 检查物理文件是否存在
        if (!File.Exists(document.FilePath))
        {
            logger.LogError("文档 {DocumentId} (文件路径: {FilePath}) 的物理文件不存在。", documentId, document.FilePath);
            throw new FileNotFoundException(MessageConstant.DocumentFileNotFoundOnServer);
        }

        // 3. 打开文件流
        // FileMode.Open: 打开一个现有文件。如果文件不存在，则抛出 FileNotFoundException。
        // FileAccess.Read: 只能读取文件。
        // FileShare.Read: 允许文件在打开后被其他进程读取。这对于预览很重要，避免文件被独占。
        try
        {
            var fileStream = new FileStream(document.FilePath, FileMode.Open, FileAccess.Read, FileShare.Read);
            return (fileStream, document.MimeType, document.FileName)!;
        }
        catch (IOException ioEx)
        {
            logger.LogError(ioEx, "无法打开文档 {DocumentId} (文件路径: {FilePath}) 的文件流。", documentId, document.FilePath);
            throw new InvalidOperationException($"无法读取文件内容: {ioEx.Message}", ioEx);
        }
    }

    // 私有辅助方法：删除数据库中的文档记录及其物理文件
    private async Task DeleteDocumentFromDbAndDisk(ApplicationDbContext context, ILogger currentLogger,
        Document documentToDelete)
    {
        // 1. 删除数据库中的片段和文档记录
        // 由于配置了OnDelete(DeleteBehavior.Cascade)，删除Document会自动删除Chunk
        context.Documents.Remove(documentToDelete);
        try
        {
            await context.SaveChangesAsync();
        }
        catch (Exception dbEx)
        {
            currentLogger.LogError(dbEx, $"[后台任务] 删除文档 {documentToDelete.Id} 的数据库记录失败。");
            // 可以在这里重新抛出，或者返回 false
            throw;
        }

        // 2. 删除服务器上的文件
        try
        {
            if (File.Exists(documentToDelete.FilePath))
            {
                await ossService.DeleteAsync(documentToDelete.FilePath); 
                currentLogger.LogInformation(
                    $"[后台任务] 已从OSS删除文档 {documentToDelete.Id} 对应的对象 {documentToDelete.FilePath}。");
            }
        }
        catch (Exception fileEx)
        {
            currentLogger.LogError(fileEx,
                $"[后台任务] 未能删除文档 {documentToDelete.Id} 对应的物理文件 {documentToDelete.FilePath}。请手动清理。");
        }
    }
}