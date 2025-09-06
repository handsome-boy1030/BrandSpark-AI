namespace MyAiChatApp.Core.Option
{
    public class EmbeddingSettings
    {
        /// <summary>
        /// 指定当前使用的AI服务提供商，例如 "Ollama"。
        /// 对应 "Provider": "Ollama"
        /// </summary>
        public string? Provider { get; set; }

        /// <summary>
        /// 包含所有与 Ollama 相关的具体配置。
        /// </summary>
        public OllamaOptions? Ollama { get; set; }
    }
}