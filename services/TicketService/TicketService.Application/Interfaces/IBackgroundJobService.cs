using TicketService.Application.Common;
using TicketService.Application.DTOs.Responses;
using SharedPref.Enums;

namespace TicketService.Application.Interfaces;

/// <summary>
/// Service để manage background job logging và tracking
/// </summary>
public interface IBackgroundJobService
{
    /// <summary>
    /// Log khi bắt đầu một background job
    /// </summary>
    Task<Guid> LogJobStartAsync(string jobName, string description, BackgroundJobType jobType = BackgroundJobType.Scheduled, string? triggeredBy = null);

    /// <summary>
    /// Log khi job hoàn thành
    /// </summary>
    Task<bool> LogJobCompletedAsync(Guid jobId, bool success, string? result = null, int? processedCount = null);

    /// <summary>
    /// Log khi job thất bại
    /// </summary>
    Task<bool> LogJobFailedAsync(Guid jobId, string errorMessage, int? errorCount = null);

    /// <summary>
    /// Update progress của job đang chạy
    /// </summary>
    Task<bool> UpdateJobProgressAsync(Guid jobId, int processedCount, string? statusMessage = null);

    /// <summary>
    /// Lấy danh sách background jobs với filter
    /// </summary>
    Task<ApiResponse<PaginatedResponseDto<BackgroundJobResponse>>> GetJobsAsync(
        int pageNumber = 1, 
        int pageSize = 20,
        string? jobName = null,
        BackgroundJobStatus? status = null,
        DateTime? fromDate = null,
        DateTime? toDate = null);

    /// <summary>
    /// Lấy chi tiết 1 background job
    /// </summary>
    Task<ApiResponse<BackgroundJobResponse>> GetJobByIdAsync(Guid jobId);

    /// <summary>
    /// Cleanup old background job logs (giữ lại 30 ngày gần nhất)
    /// </summary>
    Task<int> CleanupOldJobLogsAsync(int keepDays = 30);
} 