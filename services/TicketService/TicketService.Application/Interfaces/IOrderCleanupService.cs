namespace TicketService.Application.Interfaces;

/// <summary>
/// Service để cleanup expired orders và restore inventory + discount usage
/// </summary>
public interface IOrderCleanupService
{
    /// <summary>
    /// Cleanup tất cả expired orders trong hệ thống
    /// </summary>
    /// <returns>Số lượng orders đã cleanup</returns>
    Task<int> CleanupExpiredOrdersAsync();

    /// <summary>
    /// Cleanup expired orders cho 1 event cụ thể
    /// </summary>
    /// <param name="eventId">ID của event</param>
    /// <returns>Số lượng orders đã cleanup</returns>
    Task<int> CleanupExpiredOrdersByEventAsync(string eventId);
} 