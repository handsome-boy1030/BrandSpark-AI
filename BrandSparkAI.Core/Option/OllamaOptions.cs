// 位置: BrandSparkAI.Common/Options/OllamaOptions.cs

namespace MyAiChatApp.Core.Option
{
    public class OllamaOptions
    {
        /// <summary>
        /// Ollama 服务的 API 地址。
        /// 对应 "ServiceUrl": "http://localhost:11434"
        /// </summary>
        public string? ServiceUrl { get; set; }

        /// <summary>
        /// 用于生成文本向量的嵌入模型。
        /// 对应 "EmbeddingModel": "nomic-embed-text"
        /// </summary>
        public string? EmbeddingModel { get; set; }

        /// <summary>
        /// 用于聊天对话的大语言模型。
        /// 对应 "ChatModel": "qwen2:1.5b"
        /// </summary>
        public string? ChatModel { get; set; }

        /// <summary>
        /// 用于处理图像的多模态视觉模型。
        /// 对应 "VisionModel": "llava-phi3"
        /// </summary>
        public string? VisionModel { get; set; }
    }
}