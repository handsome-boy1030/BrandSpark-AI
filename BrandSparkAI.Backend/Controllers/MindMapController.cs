using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MyAiChatApp.Common.Dto;
using MyAiChatApp.Common.Dto.MindMapDtos;
using MyAiChatApp.Common.utils;
using MyAiChatApp.Core.Filters;
using MyAiChatApp.Core.Services;

namespace MyAiChatApp.Backend.Controllers
{
    [ApiController]
    [Route("/mindmaps")]
    [Authorize]
    public class MindMapController(IMindMapService mindMapService) : ControllerBase
    {
        [HttpGet]
        [InjectUserId]
        public async Task<IActionResult> GetMindMapList(long userId)
        {
            var mindMaps = await mindMapService.GetMindMapsAsync(userId);
            return Ok(AjaxResult.Success(mindMaps));
        }

        [HttpGet("{id}")]
        [InjectUserId]
        public async Task<IActionResult> GetMindMap(long id, long userId)
        {
            var mindMap = await mindMapService.GetMindMapByIdAsync(id, userId);
            if (mindMap == null)
            {
                return NotFound(AjaxResult.Error("思维导图不存在或无权访问"));
            }
            return Ok(AjaxResult.Success(mindMap));
        }

        [HttpPost]
        [InjectUserId]
        public async Task<IActionResult> CreateMindMap([FromBody] MindMapDto mindMapDto, long userId)
        {
            var createdMindMap = await mindMapService.CreateMindMapAsync(mindMapDto, userId);
            return Ok(AjaxResult.Success(createdMindMap));
        }

        [HttpPut("{id}")]
        [InjectUserId]
        public async Task<IActionResult> UpdateMindMap(long id, [FromBody] MindMapDto mindMapDto, long userId)
        {
            var success = await mindMapService.UpdateMindMapAsync(id, mindMapDto, userId);
            if (!success)
            {
                return NotFound(AjaxResult.Error("更新失败，思维导图不存在或无权访问"));
            }
            return Ok(AjaxResult.Success());
        }

        [HttpDelete("{id}")]
        [InjectUserId]
        public async Task<IActionResult> DeleteMindMap(long id, long userId)
        {
            var success = await mindMapService.DeleteMindMapAsync(id, userId);
            if (!success)
            {
                return NotFound(AjaxResult.Error("删除失败，思维导图不存在或无权访问"));
            }
            return Ok(AjaxResult.Success());
        }
        
        // --- 根据文本生成思维导图 ---
        [HttpPost("generate-from-text")]
        [InjectUserId]
        public async Task<IActionResult> GenerateMindMapFromText([FromBody] TextGenerationRequestDto request, long userId)
        {
            if (string.IsNullOrWhiteSpace(request.Text))
            {
                return BadRequest(AjaxResult.Error("请求文本不能为空。"));
            }

            var generatedMindMap = await mindMapService.GenerateMindMapFromTextAsync(request, userId);
            if (generatedMindMap == null)
            {
                return StatusCode(500, AjaxResult.Error("生成思维导图失败。"));
            }
            return Ok(AjaxResult.Success(generatedMindMap));
        }
        /**
         * 扩展思维导图节点
         */
        [HttpPost("{id}/expand-node")]
        [InjectUserId] // 假设你继续使用这个注入用户ID的Filter
        public async Task<IActionResult> ExpandMindMapNode(long id, [FromBody] NodeExpansionRequestDto request, long userId)
        {
            if (string.IsNullOrWhiteSpace(request.NodeId) || string.IsNullOrWhiteSpace(request.NodeText))
            {
                return BadRequest(AjaxResult.Error("节点ID或节点文本不能为空。"));
            }

            var updatedMindMap = await mindMapService.ExpandMindMapNodeAsync(id, request, userId);

            if (updatedMindMap == null)
            {
                return StatusCode(500, AjaxResult.Error("扩展节点失败或导图不存在。"));
            }

            return Ok(AjaxResult.Success(updatedMindMap));
        }
    }
}