using MyAiChatApp.Common.Dto.Documents;
using MyAiChatApp.Common.utils;
using MyAiChatApp.Common.VO;

namespace MyAiChatApp.Core.Services;

public interface IKnowledgeBaseService
{
    // 获取知识库文章列表，支持分页、搜索、按标签筛选
    Task<PagedResult<KnowledgeArticleVo>> GetArticlesAsync(KnowledgeQueryDto queryDto,long userId);

    // 获取单个文章详情
    Task<KnowledgeArticleDetailVo> GetArticleDetailAsync(long documentId, long userId);

    // 创建新的知识文章（可能仅上传文件，或包含富文本内容）
    Task<KnowledgeArticleVo> CreateArticleAsync(ArticleCreateDto createDto, long userId);

    // 更新知识文章（标题、标签等）
    Task<bool> UpdateArticleAsync(long documentId, ArticleUpdateDto updateDto, long userId);

    // 删除知识文章
    Task<bool> DeleteArticleAsync(long documentId, long userId);
    
    //获取全部标签
    Task<List<string>> GetAllTagsAsync();
}