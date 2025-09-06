using MyAiChatApp.Common.Dto;
using MyAiChatApp.Common.Dto.MindMapDtos;
using MyAiChatApp.Common.VO;

namespace MyAiChatApp.Core.Services
{
    public interface IMindMapService
    {
        /**
         *  获取思维导图列表
         */
        Task<List<MindMapSessionVo>> GetMindMapsAsync(long userId);

        /**
         *  获取单个思维导图的完整详情
         */
        Task<MindMapDto> GetMindMapByIdAsync(long id, long userId);

        /**
         * 创建思维导图
         */
        Task<MindMapDto> CreateMindMapAsync(MindMapDto mindMapDto, long userId);

        /**
         * 修改思维导图
         */
        Task<bool> UpdateMindMapAsync(long id, MindMapDto mindMapDto, long userId);

        /**
         * 删除思维导图
         */
        Task<bool> DeleteMindMapAsync(long id, long userId);
        
        /**
         * 根据文本生成思维导图
         */
        Task<MindMapDto> GenerateMindMapFromTextAsync(TextGenerationRequestDto textGenerationRequestDto, long userId);
        
        /**
         * 扩展思维导图节点
         */
        Task<MindMapDto?> ExpandMindMapNodeAsync(long mindMapId, NodeExpansionRequestDto request, long userId);
    }
}