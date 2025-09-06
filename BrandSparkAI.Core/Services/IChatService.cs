using MyAiChatApp.Common.Dto;
using MyAiChatApp.Common.Dto.ChatMessages;
using MyAiChatApp.Common.VO;

namespace MyAiChatApp.Core.Services
{
    public interface IChatService
    {
        //获取ai回答(流式)
        IAsyncEnumerable<string> GetAiReplyStreamAsync(ChatDto chatDto, long userId,
            CancellationToken cancellationToken);

        /**
         * 查看历史记录
         */
        Task<List<ChatMessageVo>> GetHistoryAsync(long sessionId, long userId);

        /**
        * 对话列表
        */
        Task<List<ChatSessionVo>> GetChatSessionsAsync(long userId);

        /**
         * 创建新的对话
         */
        Task<ChatSessionVo> CreateNewSessionAsync(long userId,string title);
        
        /**
         * 删除对话
         */
        Task<bool> DeleteSessionAsync(long sessionId, long userId);
        /**
         * 修改对话标题
         */
        Task<bool> UpdateSessionTitleAsync(UpdateSessionDto? updateSessionDto, long sessionId, long userId);

    }
}