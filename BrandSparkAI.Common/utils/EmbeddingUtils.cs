// BrandSparkAI.Core.utils/EmbeddingUtils.cs

using System.Buffers.Binary;
using System.Runtime.InteropServices;
// For BinaryPrimitives

// For MemoryMarshal

namespace MyAiChatApp.Common.utils;

public static class EmbeddingUtils
{
    /// <summary>
    /// 将字节数组（表示浮点数数组）转换为浮点数数组。
    /// 假定字节数组是按照 IEEE 754 单精度浮点数的标准编码的。
    /// </summary>
    /// <param name="bytes">要转换的字节数组。</param>
    /// <returns>转换后的浮点数数组。</returns>
    /// <exception cref="ArgumentException">如果字节数组的长度不是浮点数大小的倍数。</exception>
    public static float[] BytesToFloats(byte[] bytes)
    {
        if (bytes == null || bytes.Length == 0)
        {
            return Array.Empty<float>();
        }

        if (bytes.Length % sizeof(float) != 0)
        {
            throw new ArgumentException("字节数组的长度必须是浮点数大小的倍数。", nameof(bytes));
        }

        float[] floats = new float[bytes.Length / sizeof(float)];

        // 优化：使用 Span<T> 和 MemoryMarshal.Cast 进行零拷贝转换
        var byteSpan = bytes.AsSpan();
        var floatSpan = MemoryMarshal.Cast<byte, float>(byteSpan);

        // 如果系统字节序与二进制数据编码的字节序不同，则需要反转每个浮点数的字节序
        // 这里假设是小端序（little-endian），如果您的Ollama输出是大端序，可能需要调整
        if (BitConverter.IsLittleEndian) // 如果当前系统是小端，而数据是小端，则直接复制
        {
             floatSpan.CopyTo(floats.AsSpan());
        }
        else // 如果当前系统是大端，而数据是小端，则需要反转每个浮点数的字节序
        {
            for (int i = 0; i < floatSpan.Length; i++)
            {
                var val = floatSpan[i];
                // 将浮点数转换为字节，然后反转，再转回浮点数
                // 注意：BinaryPrimitives.ReadSingleLittleEndian/BigEndian 更安全和通用
                floats[i] = BinaryPrimitives.ReadSingleLittleEndian(byteSpan.Slice(i * sizeof(float), sizeof(float)));
            }
        }
        
        return floats;
    }

    /// <summary>
    /// 将浮点数数组转换为字节数组。
    /// </summary>
    /// <param name="floats">要转换的浮点数数组。</param>
    /// <returns>转换后的字节数组。</returns>
    public static byte[] FloatsToBytes(float[] floats)
    {
        if (floats == null || floats.Length == 0)
        {
            return Array.Empty<byte>();
        }

        byte[] bytes = new byte[floats.Length * sizeof(float)];
        Buffer.BlockCopy(floats, 0, bytes, 0, bytes.Length);
        return bytes;
    }

    /// <summary>
    /// 计算两个向量之间的余弦相似度。
    /// 范围从 -1（完全相反）到 1（完全相同）。
    /// </summary>
    /// <param name="vector1">第一个向量。</param>
    /// <param name="vector2">第二个向量。</param>
    /// <returns>余弦相似度。</returns>
    /// <exception cref="ArgumentException">如果向量长度不相等。</exception>
    public static float CosineSimilarity(float[] vector1, float[] vector2)
    {
        if (vector1 == null || vector2 == null || vector1.Length != vector2.Length || vector1.Length == 0)
        {
            throw new ArgumentException("向量必须是非空且长度相等。");
        }

        float dotProduct = 0.0f;
        float norm1 = 0.0f;
        float norm2 = 0.0f;

        for (int i = 0; i < vector1.Length; i++)
        {
            dotProduct += vector1[i] * vector2[i];
            norm1 += vector1[i] * vector1[i];
            norm2 += vector2[i] * vector2[i];
        }

        if (norm1 == 0.0f || norm2 == 0.0f)
        {
            return 0.0f; // 避免除以零，如果任一向量为零向量，相似度为0
        }

        return dotProduct / (MathF.Sqrt(norm1) * MathF.Sqrt(norm2));
    }
}