using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MyAiChatApp.Common.Dto.Documents;
using MyAiChatApp.Common.utils;
using MyAiChatApp.Core.Filters;
using MyAiChatApp.Core.Services;

[ApiController]
[Route("/kb")]
[Authorize]
public class KnowledgeBaseController(IKnowledgeBaseService kbService) : ControllerBase
{
    /**
     * 获取知识库文章列表，支持分页、搜索、按标签筛选
     */
    [HttpGet]
    [InjectUserId]
    public async Task<IActionResult> GetArticles([FromQuery] KnowledgeQueryDto queryDto, long userId)
    {
        var result = await kbService.GetArticlesAsync(queryDto, userId);
        return Ok(AjaxResult.Success(result));
    }

    /*
     * 获取单个文章
     */
    [HttpGet("{id}")]
    [InjectUserId]
    public async Task<IActionResult> GetArticle(long id, long userId)
    {
        var article = await kbService.GetArticleDetailAsync(id, userId);
        return Ok(AjaxResult.Success(article));
    }
    /**
     * 创建新的知识文章（可能仅上传文件，或包含富文本内容）
     */
    [HttpPost("articles")]
    [InjectUserId]
    // FromForm] 来接收 multipart/form-data
    public async Task<IActionResult> CreateArticle([FromForm] ArticleCreateDto createDto, long userId)
    {
        // Service层将负责处理DTO，判断是文件还是内容
        var articleVo = await kbService.CreateArticleAsync(createDto, userId);

        if (articleVo == null)
        {
            return BadRequest(AjaxResult.Error("创建文章失败，请检查提交的内容。"));
        }

        // 返回 201 Created 状态码，并附带新创建的资源信息
        return CreatedAtAction(nameof(GetArticle), new { id = articleVo.Id }, AjaxResult.Success(articleVo));
    }
    /**
     * 更新知识文章（标题、标签等）
     */
    [HttpPut("{id}")]
    [InjectUserId]
    public async Task<IActionResult> UpdateArticle(long id, [FromBody] ArticleUpdateDto updateDto, long userId)
    {
        var success = await kbService.UpdateArticleAsync(id, updateDto, userId);
        if (success) return Ok(AjaxResult.Success("更新成功"));
        return BadRequest(AjaxResult.Error("更新失败"));
    }
    /**
    * 删除知识文章
     */
    [HttpDelete("{id}")]
    [InjectUserId]
    public async Task<IActionResult> DeleteArticle(long id, long userId)
    {
        var success = await kbService.DeleteArticleAsync(id, userId);
        if (success) return Ok(AjaxResult.Success("删除成功"));
        return BadRequest(AjaxResult.Error("删除失败"));
    }
    // --- 获取所有可用标签 ---
    [HttpGet("tags")]
    public async Task<IActionResult> GetAllTags()
    {
        var tags = await kbService.GetAllTagsAsync();
        return Ok(AjaxResult.Success(tags));
    }
}