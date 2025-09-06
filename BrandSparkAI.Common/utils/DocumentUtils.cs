using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;
using UglyToad.PdfPig;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using OfficeOpenXml;
namespace MyAiChatApp.Common.utils;

public static class DocumentUtils
{
    /// <summary>
    /// 计算两个向量之间的余弦相似度。
    /// </summary>
    /// <param name="vectorA">第一个向量。</param>
    /// <param name="vectorB">第二个向量。</param>
    /// <returns>返回 0 到 1 之间的相似度得分。如果输入无效，则返回 0。</returns>
    public static float CosineSimilarity(float[] vectorA, float[] vectorB)
    {
        if (vectorA == null || vectorB == null || vectorA.Length != vectorB.Length || vectorA.Length == 0)
        {
            return 0.0f;
        }

        float dotProduct = 0.0f;
        float magnitudeA = 0.0f;
        float magnitudeB = 0.0f;

        for (int i = 0; i < vectorA.Length; i++)
        {
            dotProduct += vectorA[i] * vectorB[i];
            magnitudeA += vectorA[i] * vectorA[i];
            magnitudeB += vectorB[i] * vectorB[i];
        }

        magnitudeA = MathF.Sqrt(magnitudeA);
        magnitudeB = MathF.Sqrt(magnitudeB);

        if (magnitudeA == 0.0f || magnitudeB == 0.0f)
        {
            return 0.0f;
        }

        return dotProduct / (magnitudeA * magnitudeB);
    }
 /// <summary>
    /// 将长文本分割成具有重叠的片段。
    /// </summary>
    public static List<string> SplitTextIntoChunks(string text, int chunkMinLength, int chunkOverlap)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return new List<string>();
        }
        
        // --在分割前先进行文本清洗 ---
        string cleanedText = text;

        var chunks = new List<string>();
        if (cleanedText.Length <= chunkMinLength)
        {
            if(!string.IsNullOrWhiteSpace(cleanedText)) // 确保清洗后不为空
            {
               chunks.Add(cleanedText);
            }
            return chunks;
        }

        // 使用一个更简单的、基于固定长度的分割策略，以避免因段落过长导致的问题
        int currentIndex = 0;
        while (currentIndex < cleanedText.Length)
        {
            int length = Math.Min(chunkMinLength, cleanedText.Length - currentIndex);
            string chunk = cleanedText.Substring(currentIndex, length);
            
            if(!string.IsNullOrWhiteSpace(chunk))
            {
                chunks.Add(chunk);
            }
            
            currentIndex += chunkMinLength - chunkOverlap;
            if (currentIndex >= cleanedText.Length)
            {
                break;
            }
        }
        
        return chunks;
    }
    

    /// <summary>
    /// 【终极强化版】私有文本清洗方法
    /// </summary>
    private static string SanitizeText(string inputText)
    {
        if (string.IsNullOrEmpty(inputText))
        {
            return string.Empty;
        }

        var result = inputText;

        // 1. 移除 Word 中所有复杂的域代码。
        //    这个正则表达式会匹配并移除整个 {...} 结构，如果它包含像 'HYPERLINK', 'PAGEREF' 等关键字。
        //    同时也移除了单独的域代码关键字及其参数。
        result = Regex.Replace(result, @"\{(?:HYPERLINK|PAGEREF|TOC|STYLEREF|SEQ|REF|DOCPROPERTY|MERGEFIELD|XE|TC|INCLUDEPICTURE)[^}]+\}", " ", RegexOptions.IgnoreCase);
        result = Regex.Replace(result, @"\b(PAGEREF|TOC|STYLEREF|SEQ|REF|HYPERLINK|DOCPROPERTY|MERGEFIELD|XE|TC|INCLUDEPICTURE)\b.*?(?=\r|\n|$)", " ", RegexOptions.IgnoreCase);
        
        // 2. 移除 URL, IP 地址, 和 Email 地址
        result = Regex.Replace(result, @"(http[s]?://|ftp://|www\.)[^\s]+", " ");
        result = Regex.Replace(result, @"\b\d{1,3}\.\d{1,3}\.\d{1,3}\.\d{1,3}(:\d+)?\b", " ");
        result = Regex.Replace(result, @"\b[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Z|a-z]{2,}\b", " ");
        
        // 3. 移除 Excel 公式占位符
        result = Regex.Replace(result, @"=DISPIMG\([^)]+\)", " ");
        
        // 4. 移除所有不是中文、英文、数字或常见标点符号的字符。
        //    这是一个“白名单”策略，只保留我们认为是安全和有意义的字符。
        //    \p{L} -> 任何语言的字母 (包括汉字)
        //    \p{N} -> 任何语言的数字
        //    \s -> 空白字符 (空格, \t, \n, \r)
        //    .,;:!?'"()[]{}<>@#$%^&*_+-=/|\\`~ -> 常用标点符号
        //    [^...] -> 匹配所有不在这个集合里的字符
        result = Regex.Replace(result, @"[^\p{L}\p{N}\s.,;:!?'""()\[\]{}<>@#$%^&*_+=\-/|\\`~]", " ");

        // 5. 将多个连续的空白字符替换为单个空格
        result = Regex.Replace(result, @"\s+", " ");

        return result.Trim();
    }

    /// <summary>
    /// 根据文件流和MIME类型异步解析文件内容为文本。
    /// </summary>
    /// <param name="fileStream">文件的数据流。</param>
    /// <param name="mimeType">文件的MIME类型。</param>
    /// <param name="logger">用于记录日志的日志器。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>文件的文本内容。</returns>
    public static async Task<string> ParseFileContentAsync(Stream fileStream, string mimeType, ILogger logger, CancellationToken cancellationToken)
    {
        try
        {
            // 确保流的位置在开头
            if (fileStream.CanSeek)
            {
                fileStream.Seek(0, SeekOrigin.Begin);
            }

            return mimeType switch
            {
                "application/pdf" => await Task.Run(() => ParsePdf(fileStream), cancellationToken),
                var type when type.StartsWith("text/") => await new StreamReader(fileStream).ReadToEndAsync(cancellationToken),
                "application/vnd.openxmlformats-officedocument.wordprocessingml.document" => await Task.Run(() => ParseDocx(fileStream), cancellationToken),
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet" => await Task.Run(() => ParseExcel(fileStream), cancellationToken),
                "application/vnd.ms-excel" => throw new NotSupportedException("不支持旧版 .xls 格式，请使用 .xlsx 格式。"),
                "application/msword" => throw new NotSupportedException("不支持旧版 .doc 格式，请使用 .docx 格式。"),
                _ => HandleUnsupportedType(mimeType, "Stream", logger) // filePath 参数用 "Stream" 代替
            };
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "从流解析文件时发生错误。MIME类型: {MimeType}", mimeType);
            throw new InvalidOperationException($"无法解析文件流。", ex);
        }
    }

        // --- 【新增代码块：开始】 ---

    private static string ParseExcel(Stream fileStream)
    {
        var sb = new StringBuilder();
        // EPPlus可以直接从Stream加载
        using (var package = new ExcelPackage(fileStream))
        {
            foreach (var worksheet in package.Workbook.Worksheets)
            {
                // ... (循环内部的逻辑与您已有的 ParseExcel(string filePath) 完全相同)
                if (worksheet.Dimension == null) continue;
                for (int row = 1; row <= worksheet.Dimension.End.Row; row++)
                {
                    var rowSb = new StringBuilder();
                    for (int col = 1; col <= worksheet.Dimension.End.Column; col++)
                    {
                        var cellValue = worksheet.Cells[row, col].Text;
                        if (!string.IsNullOrWhiteSpace(cellValue))
                        {
                            rowSb.Append(cellValue).Append("\t");
                        }
                    }
                    if (rowSb.Length > 0)
                    {
                        sb.AppendLine(rowSb.ToString().TrimEnd('\t'));
                    }
                }
            }
        }
        return sb.ToString();
    }

    private static string ParseDocx(Stream fileStream)
    {
        var sb = new StringBuilder();
        // WordprocessingDocument可以直接从Stream打开
        using (WordprocessingDocument wordDoc = WordprocessingDocument.Open(fileStream, false))
        {
            if (wordDoc.MainDocumentPart?.Document.Body != null)
            {
                foreach (var para in wordDoc.MainDocumentPart.Document.Body.Elements<Paragraph>())
                {
                    sb.AppendLine(para.InnerText);
                }
            }
        }
        return sb.ToString();
    }

    private static string ParsePdf(Stream fileStream)
    {
        // PdfPig可以直接从Stream打开
        using (var document = PdfDocument.Open(fileStream))
        {
            var sb = new StringBuilder();
            foreach (UglyToad.PdfPig.Content.Page page in document.GetPages())
            {
                sb.AppendLine(page.Text);
            }
            return sb.ToString();
        }
    }

    //都不是
    private static string HandleUnsupportedType(string mimeType, string filePath, ILogger logger)
    {
        logger.LogWarning("不支持解析的文件类型: {MimeType} at {FilePath}", mimeType, filePath);
        // 返回空字符串或根据业务需求抛出异常
        // 返回空字符串让流程继续，但该文件无内容；抛出异常则会中断该文件的处理流程
        return string.Empty;
    }
}