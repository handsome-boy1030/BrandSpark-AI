using System.Threading;
using System.Threading.Tasks;

namespace MyAiChatApp.Core.Clients;


/**
 * 通用文本嵌入服务提供者接口
 */
public interface IEmbeddingOllama
{
    /**
     * 获取给定文本的嵌入向量
     */
    Task<float[]> GetEmbeddingAsync(string text, CancellationToken cancellationToken = default);
}