using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using SharedPref.Enums;
using SharedPref.Hubs;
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
    private readonly IHubContext<NotificationHub> _hubContext;

    public BackgroundJobController(IBackgroundJobService backgroundJobService, IHubContext<NotificationHub> hubContext)
    {
        _backgroundJobService = backgroundJobService;
        _hubContext = hubContext;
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
        var result = await _backgroundJobService.GetJobsAsync(pageNumber, pageSize, jobName, status, fromDate, toDate);
        
        if (result.Success)
        {
            // Send realtime update to admin group
            await _hubContext.Clients.Group("AdminGroup").SendAsync("BackgroundJobsFetched", result.Data);
        }
        
        return result;
    }

    /// <summary>
    /// Lấy chi tiết một background job
    /// </summary>
    [HttpGet("{jobId}")]
    public async Task<ApiResponse<BackgroundJobResponse>> GetJobById(Guid jobId)
    {
        var result = await _backgroundJobService.GetJobByIdAsync(jobId);
        
        if (result.Success)
        {
            // Send realtime update to admin group
            await _hubContext.Clients.Group("AdminGroup").SendAsync("BackgroundJobDetailsFetched", result.Data);
        }
        
        return result;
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