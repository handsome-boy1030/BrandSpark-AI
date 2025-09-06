using Microsoft.EntityFrameworkCore;
using MyAiChatApp.Common.Dto;
using MyAiChatApp.Common.Dto.Documents;
using MyAiChatApp.Common.Status;
using MyAiChatApp.Common.utils;
using MyAiChatApp.Common.VO;
using MyAiChatApp.Core.config;

namespace MyAiChatApp.Core.Services.IServices;

public class KnowledgeBaseService(ApplicationDbContext db, IDocumentService documentService) : IKnowledgeBaseService
{
    /**
    * 获取知识库文章列表，支持分页、搜索、按标签筛选
    */
    public async Task<PagedResult<KnowledgeArticleVo>> GetArticlesAsync(KnowledgeQueryDto queryDto, long userId)
    {
        var query = db.Documents
            .Where(d => d.UserId == userId && d.IsKnowledge == true && d.Status == DocumentStatus.Active) // 只查询激活的知识
            .AsNoTracking();

        // 按搜索词筛选 (可搜索标题和描述)
        if (!string.IsNullOrWhiteSpace(queryDto.SearchTerm))
        {
            query = query.Where(d =>
                d.Title.Contains(queryDto.SearchTerm) ||
                (d.Description != null && d.Description.Contains(queryDto.SearchTerm)));
        }

        // 按标签筛选
        if (queryDto.Tags != null && queryDto.Tags.Any())
        {
            // 这会筛选出至少包含一个指定标签的文档
            query = query.Where(d => d.DocumentTags.Any(dt => queryDto.Tags.Contains(dt.Tag.Name)));
        }

        //总的条数
        var totalRecords = await query.CountAsync();

        //构建列表返回
        var articles = await query
            .OrderByDescending(d => d.UpdateTime)
            .Skip((queryDto.PageNumber - 1) * queryDto.PageSize)
            .Take(queryDto.PageSize)
            .Select(d => new KnowledgeArticleVo
            {
                Id = d.Id,
                Title = d.Title,
                FileSize = d.FileSize,
                UpdateTime = d.UpdateTime.ToString("yyyy-MM-dd HH:mm:ss"),
                Tags = d.DocumentTags.Select(dt => dt.Tag.Name).ToList(),
                Summary = d.Description ?? "暂无摘要"
            })
            .ToListAsync();

        return new PagedResult<KnowledgeArticleVo>(articles, totalRecords, queryDto.PageNumber, queryDto.PageSize);
    }

    /*
     * 获取单个文章
     */
    public async Task<KnowledgeArticleDetailVo> GetArticleDetailAsync(long documentId, long userId)
    {
        // 1. 查询文章的元数据和标签
        var article = await db.Documents
            .Include(d => d.DocumentTags) // <-- 第一步：包含 DocumentTags 中间表
            .ThenInclude(dt => dt.Tag) // <-- 第二步：从中间表包含 Tag 实体
            .Where(d => d.Id == documentId && d.UserId == userId && d.IsKnowledge == true)
            .Select(d => new KnowledgeArticleDetailVo
            {
                Id = d.Id,
                Title = d.Title,
                FileName = d.FileName!,
                FileSize = d.FileSize,
                UpdateTime = d.UpdateTime.ToString("yyyy-MM-dd HH:mm:ss"),
                // 现在 d.DocumentTags 将会有数据
                Tags = d.DocumentTags.Select(dt => dt.Tag.Name).ToList(),
                Summary = d.Description ?? "暂无摘要",
                PreviewUrl = $"/documents/preview/{d.Id}"
            })
            .AsNoTracking() // 添加 AsNoTracking 以提高只读查询性能
            .FirstOrDefaultAsync();

        if (article == null)
        {
            throw new Exception("文章不存在或无权访问。");
        }

        // 2. 查询并拼接文章的所有文本片段
        var chunks = await db.DocumentChunks
            .Where(c => c.DocumentId == documentId)
            .OrderBy(c => c.ChunkIndex)
            .Select(c => c.Content)
            .ToListAsync();
        // 3. 将拼接好的内容赋值给 VO
        // 使用 string.Join("\n\n", chunks) 可以在片段之间添加一个空行，使格式更清晰
        article.Content = string.Join("\n\n", chunks);
        return article;
    }

    /**
    * 创建新的知识文章（可能仅上传文件，或包含富文本内容）
    */
    public async Task<KnowledgeArticleVo> CreateArticleAsync(ArticleCreateDto createDto, long userId)
    {
        // 1. 将 ArticleCreateDto 转换为 DocumentUploadDto
        // 前端应该确保 IsKnowledgeArticle 字段为 true
        var documentDto = new DocumentUploadDto
        {
            File = createDto.File,
            Description = createDto.Description,
            IsKnowledgeArticle = true // 关键！确保它被标记为知识库文章
        };

        // 2. 调用现有的文档上传和处理服务
        // 这个服务会处理文件保存、数据库记录创建和后台处理（分割、嵌入）
        var newDocumentVo =
            await documentService.UploadAndProcessDocumentAsync(documentDto, userId, CancellationToken.None);

        // 3. 处理标签（如果创建时允许指定标签）
        if (createDto.Tags != null && createDto.Tags.Any())
        {
            // 创建成功后，根据返回的 newDocumentVo.Id 更新标签
            var updateDto = new ArticleUpdateDto
            {
                Title = newDocumentVo.FileName,
                Description = newDocumentVo.Description,
                Tags = createDto.Tags
            };
            await UpdateArticleAsync(newDocumentVo.Id, updateDto, userId);
        }

        // 4. 将 DocumentVo 转换为 KnowledgeArticleVo
        // 这里需要根据Id重新查询一次，以获取完整的 KnowledgeArticleVo
        var result = await GetArticleDetailAsync(newDocumentVo.Id, userId);

        // 或者直接手动映射，如果字段足够的话
        return new KnowledgeArticleVo
        {
            Id = result.Id,
            Title = result.Title,
            Summary = result.Summary,
            Tags = result.Tags,
            UpdateTime = result.UpdateTime,
            FileSize = result.FileSize
        };
    }

    /**
     * 更新知识文章（标题、标签等）
     */
    public async Task<bool> UpdateArticleAsync(long documentId, ArticleUpdateDto updateDto, long userId)
    {
        var document = await db.Documents
            .Include(d => d.DocumentTags)
            .ThenInclude(dt => dt.Tag) // 【重要】同时包含Tag实体，以便获取现有标签名
            .FirstOrDefaultAsync(d => d.Id == documentId && d.UserId == userId);

        if (document == null) return false;

        // 更新基础字段
        document.Title = updateDto.Title;
        document.Description = updateDto.Description;
        document.UpdateTime = DateTime.UtcNow;


        // 1. 获取所有可用的标签及其ID，用于快速查找
        var availableTags = await db.Tags.ToDictionaryAsync(t => t.Name, t => t.Id);

        // 2. 找出需要删除的旧标签关联
        var currentTagNames = document.DocumentTags.Select(dt => dt.Tag.Name).ToList();
        var tagsToRemove = document.DocumentTags
            .Where(dt => !updateDto.Tags.Contains(dt.Tag.Name))
            .ToList();

        if (tagsToRemove.Any())
        {
            db.DocumentTags.RemoveRange(tagsToRemove);
        }

        // 3. 找出需要新增的标签关联
        var tagNamesToAdd = updateDto.Tags.Except(currentTagNames).ToList();

        foreach (var tagName in tagNamesToAdd)
        {
            // 确保要添加的标签是系统中预定义的
            if (availableTags.TryGetValue(tagName, out var tagId))
            {
                document.DocumentTags.Add(new DocumentTag { DocumentId = documentId, TagId = tagId });
            }
            else
            {
                // 如果前端提交了一个不存在的标签，我们可以选择忽略它或抛出异常
                // 这里我们选择忽略，以增强接口的健壮性
                Console.WriteLine($"警告: 尝试为文档 {documentId} 添加一个不存在的标签 '{tagName}'。该操作已被忽略。");
            }
        }

        return await db.SaveChangesAsync() > 0;
    }

    /**
    * 删除知识文章
     */
    public async Task<bool> DeleteArticleAsync(long documentId, long userId)
    {
        // 直接复用DocumentService中的删除逻辑，它会处理文件和所有关联数据
        return await documentService.DeleteDocumentAsync(documentId, userId);
    }

    /**
     * 获取全部标签
     */
    public async Task<List<string>> GetAllTagsAsync()
    {
        // 从数据库中查询所有标签的名称，并按名称排序
        return await db.Tags
            .AsNoTracking()
            .OrderBy(t => t.Name)
            .Select(t => t.Name)
            .ToListAsync();
    }
}