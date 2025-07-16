using TicketService.Application.Common;

namespace TicketService.Application.Interfaces;

/// <summary>
/// Service để xử lý rollback các operations khi payment thất bại
/// </summary>
public interface IPaymentRollbackService
{
    /// <summary>
    /// Rollback toàn bộ khi payment thất bại
    /// Restore: inventory, discount usage, order status
    /// </summary>
    /// <param name="orderId">ID của order cần rollback</param>
    /// <param name="reason">Lý do rollback</param>
    /// <returns>True nếu rollback thành công</returns>
    Task<bool> RollbackFailedPaymentAsync(string orderId, string reason);

    /// <summary>
    /// Rollback khi ticket generation thất bại sau payment thành công
    /// Cần cẩn thận vì user đã trả tiền
    /// </summary>
    /// <param name="orderId">ID của order</param>
    /// <param name="paymentId">ID của payment đã thành công</param>
    /// <param name="reason">Lý do ticket generation thất bại</param>
    /// <returns>True nếu rollback thành công</returns>
    Task<bool> RollbackTicketGenerationFailureAsync(string orderId, string paymentId, string reason);

    /// <summary>
    /// Rollback partial payment operations
    /// Khi một số bước thành công nhưng bước khác thất bại
    /// </summary>
    /// <param name="orderId">ID của order</param>
    /// <param name="completedSteps">Các bước đã hoàn thành cần rollback</param>
    /// <param name="reason">Lý do rollback</param>
    /// <returns>True nếu rollback thành công</returns>
    Task<bool> RollbackPartialPaymentAsync(string orderId, List<string> completedSteps, string reason);

    /// <summary>
    /// Restore inventory cho một order cụ thể
    /// </summary>
    /// <param name="orderId">ID của order</param>
    /// <returns>True nếu restore thành công</returns>
    Task<bool> RestoreInventoryAsync(string orderId);

    /// <summary>
    /// Restore discount usage cho một order cụ thể  
    /// </summary>
    /// <param name="orderId">ID của order</param>
    /// <returns>True nếu restore thành công</returns>
    Task<bool> RestoreDiscountUsageAsync(string orderId);

    /// <summary>
    /// Rollback side effects (attendance, sold tickets count, etc.)
    /// </summary>
    /// <param name="orderId">ID của order</param>
    /// <returns>True nếu rollback thành công</returns>
    Task<bool> RollbackSideEffectsAsync(string orderId);

    /// <summary>
    /// Log rollback activity để audit trail
    /// </summary>
    /// <param name="orderId">ID của order</param>
    /// <param name="rollbackType">Loại rollback</param>
    /// <param name="reason">Lý do rollback</param>
    /// <param name="success">Kết quả rollback</param>
    /// <param name="details">Chi tiết rollback</param>
    Task LogRollbackActivityAsync(string orderId, string rollbackType, string reason, bool success, string? details = null);
} 