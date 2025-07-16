using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SharedPref.Enums;
using TicketService.Application.Common;
using TicketService.Application.DTOs.Responses;
using TicketService.Application.Interfaces;

namespace TicketService.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin")] // Chỉ Admin mới được xem background jobs
public class BackgroundJobController : ControllerBase
{
    private readonly IBackgroundJobService _backgroundJobService;

    public BackgroundJobController(IBackgroundJobService backgroundJobService)
    {
        _backgroundJobService = backgroundJobService;
    }

    /// <summary>
    /// Lấy danh sách background jobs với filter
    /// </summary>
    [HttpGet]
    public async Task<ApiResponse<PaginatedResponseDto<BackgroundJobResponse>>> GetJobs(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? jobName = null,
        [FromQuery] BackgroundJobStatus? status = null,
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null)
    {
        return await _backgroundJobService.GetJobsAsync(pageNumber, pageSize, jobName, status, fromDate, toDate);
    }

    /// <summary>
    /// Lấy chi tiết một background job
    /// </summary>
    [HttpGet("{jobId}")]
    public async Task<ApiResponse<BackgroundJobResponse>> GetJobById(Guid jobId)
    {
        return await _backgroundJobService.GetJobByIdAsync(jobId);
    }

    /// <summary>
    /// Cleanup old background job logs
    /// </summary>
    [HttpPost("cleanup-old-logs")]
    public async Task<ApiResponse<int>> CleanupOldLogs([FromQuery] int keepDays = 30)
    {
        try
        {
            var deletedCount = await _backgroundJobService.CleanupOldJobLogsAsync(keepDays);
            return ApiResponse<int>.Succeed(deletedCount, $"Cleaned up {deletedCount} old job logs");
        }
        catch (Exception ex)
        {
            return ApiResponse<int>.Fail($"Error cleaning up old logs: {ex.Message}");
        }
    }

    /// <summary>
    /// Lấy thống kê background jobs
    /// </summary>
    [HttpGet("statistics")]
    public async Task<ApiResponse<object>> GetStatistics()
    {
        try
        {
            var last24Hours = DateTime.UtcNow.AddDays(-1);
            var last7Days = DateTime.UtcNow.AddDays(-7);

            var stats = new
            {
                Last24Hours = new
                {
                    Total = (await _backgroundJobService.GetJobsAsync(1, 1000, fromDate: last24Hours)).Data?.Items.Count ?? 0,
                    Completed = (await _backgroundJobService.GetJobsAsync(1, 1000, status: BackgroundJobStatus.Completed, fromDate: last24Hours)).Data?.Items.Count ?? 0,
                    Failed = (await _backgroundJobService.GetJobsAsync(1, 1000, status: BackgroundJobStatus.Failed, fromDate: last24Hours)).Data?.Items.Count ?? 0,
                    Running = (await _backgroundJobService.GetJobsAsync(1, 1000, status: BackgroundJobStatus.Running, fromDate: last24Hours)).Data?.Items.Count ?? 0
                },
                Last7Days = new
                {
                    Total = (await _backgroundJobService.GetJobsAsync(1, 1000, fromDate: last7Days)).Data?.Items.Count ?? 0,
                    Completed = (await _backgroundJobService.GetJobsAsync(1, 1000, status: BackgroundJobStatus.Completed, fromDate: last7Days)).Data?.Items.Count ?? 0,
                    Failed = (await _backgroundJobService.GetJobsAsync(1, 1000, status: BackgroundJobStatus.Failed, fromDate: last7Days)).Data?.Items.Count ?? 0
                }
            };

            return ApiResponse<object>.Succeed(stats);
        }
        catch (Exception ex)
        {
            return ApiResponse<object>.Fail($"Error getting statistics: {ex.Message}");
        }
    }
} 