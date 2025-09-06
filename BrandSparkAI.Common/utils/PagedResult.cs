// BrandSparkAI.Common/utils/PagedResult.cs

namespace MyAiChatApp.Common.utils;

/// <summary>
/// 通用分页结果封装类
/// </summary>
/// <typeparam name="T">要分页的数据类型</typeparam>
public class PagedResult<T>
{
    /// <summary>
    /// 当前页码
    /// </summary>
    public int PageNumber { get; set; }

    /// <summary>
    /// 每页记录数
    /// </summary>
    public int PageSize { get; set; }

    /// <summary>
    /// 总记录数
    /// </summary>
    public int TotalRecords { get; set; }

    /// <summary>
    /// 总页数
    /// </summary>
    public int TotalPages { get; set; }

    /// <summary>
    /// 当前页的数据列表
    /// </summary>
    public List<T> Items { get; set; }

    /// <summary>
    /// 默认构造函数
    /// </summary>
    public PagedResult()
    {
        Items = new List<T>();
    }

    /// <summary>
    /// 构造函数
    /// </summary>
    /// <param name="items">当前页的数据</param>
    /// <param name="totalRecords">总记录数</param>
    /// <param name="pageNumber">当前页码</param>
    /// <param name="pageSize">每页大小</param>
    public PagedResult(List<T> items, int totalRecords, int pageNumber, int pageSize)
    {
        Items = items;
        TotalRecords = totalRecords;
        PageNumber = pageNumber;
        PageSize = pageSize;
        // 向上取整计算总页数
        TotalPages = (int)Math.Ceiling(totalRecords / (double)pageSize);
    }
}