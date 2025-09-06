namespace MyAiChatApp.Common.Dto.MindMapDtos
{
    //思维导图DTO
    public class MindMapDto
    {
        public long? Id { get; set; }
        public string? Title { get; set; }
        // 对应前端思维导图库生成的完整JSON结构
        public string? MindMapDataJson { get; set; }
    }
}