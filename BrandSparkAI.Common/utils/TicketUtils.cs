// BrandSparkAI.Common/utils/TicketUtils.cs

using System.Collections.Concurrent;

namespace MyAiChatApp.Common.utils;

public static class TicketUtils
{
    // 使用线程安全的字典作为内存缓存来存储票据
    // key: 票据字符串 (ticket)
    // value: 包含文档ID和用户ID的元组，以及票据的过期时间
    private static readonly ConcurrentDictionary<string, (long DocumentId, long UserId, DateTime Expiry)> Tickets = new();

    // 定期清理过期票据的计时器
    private static readonly Timer _cleanupTimer;

    // 静态构造函数，在类第一次被访问时执行，用于初始化清理任务
    static TicketUtils()
    {
        // 每分钟检查一次并清理过期的票据
        _cleanupTimer = new Timer(CleanupExpiredTickets, null, TimeSpan.Zero, TimeSpan.FromMinutes(1));
    }

    /// <summary>
    /// 为指定的文档和用户生成一个唯一的、有有效期的访问票据。
    /// </summary>
    /// <param name="documentId">文档ID</param>
    /// <param name="userId">用户ID</param>
    /// <param name="expiryMinutes">票据的有效期（分钟），默认为5分钟</param>
    /// <returns>生成的票据字符串</returns>
    public static string GenerateTicket(long documentId, long userId, int expiryMinutes = 5)
    {
        var ticket = Guid.NewGuid().ToString("N");
        var expiryTime = DateTime.UtcNow.AddMinutes(expiryMinutes);

        // 将票据和其关联信息存入字典
        Tickets[ticket] = (documentId, userId, expiryTime);

        return ticket;
    }

    /// <summary>
    /// 验证一个票据是否有效。如果有效，则返回关联的文档ID和用户ID。
    /// </summary>
    /// <param name="ticket">要验证的票据字符串</param>
    /// <param name="documentId">如果验证成功，则返回文档ID</param>
    /// <param name="userId">如果验证成功，则返回用户ID</param>
    /// <returns>如果票据有效且未过期，则返回 true；否则返回 false。</returns>
    public static bool ValidateTicket(string ticket, out long documentId, out long userId)
    {
        documentId = 0;
        userId = 0;
        
        // 尝试从字典中移除票据（实现一次性使用）
        if (Tickets.TryRemove(ticket, out var ticketData))
        {
            // 检查票据是否已过期
            if (DateTime.UtcNow > ticketData.Expiry)
            {
                return false; // 票据已过期
            }

            documentId = ticketData.DocumentId;
            userId = ticketData.UserId;
            return true; // 票据有效
        }

        return false; // 票据不存在
    }
    
    /// <summary>
    /// 定期执行的清理方法，用于移除字典中所有已过期的票据。
    /// </summary>
    private static void CleanupExpiredTickets(object? state)
    {
        var now = DateTime.UtcNow;
        var expiredKeys = Tickets.Where(pair => pair.Value.Expiry < now).Select(pair => pair.Key).ToList();

        foreach (var key in expiredKeys)
        {
            Tickets.TryRemove(key, out _);
        }
    }
}