using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using FeedbackService.Application.DTOs.Requests;
using FeedbackService.Application.DTOs.Responses;
using FeedbackService.Application.Common;
using FeedbackService.Application.Interfaces;
using System.Security.Claims;
using System.Text.Json;
using SharedPref.Enums;
using Data.Mongo.Entities;
using Microsoft.AspNetCore.SignalR;
using Gateway.Hubs;

namespace FeedbackService.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ReportController : ControllerBase
    {
        private readonly IReportService _reportService;
        private readonly ILogger<ReportController> _logger;
        private readonly IHubContext<NotificationHub> _hubContext;

        public ReportController(IReportService reportService, ILogger<ReportController> logger, IHubContext<NotificationHub> hubContext)
        {
            _reportService = reportService;
            _logger = logger;
            _hubContext = hubContext;
        }

        [HttpPost("event/{eventId}")]
        [Authorize]
        public async Task<IActionResult> ReportEvent(Guid eventId, [FromBody] ReportDto reportDto)
        {
            try
            {
                var reporterId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(reporterId))
                {
                    return Unauthorized();
                }

                var result = await _reportService.ReportEventAsync(eventId, reportDto, reporterId);
                if (result.Flag)
                {
                    await _hubContext.Clients.All.SendAsync("OnReportCreated", result.Data);
                }
                return Ok(result);
            }
            catch (Exception ex)
            {
                return StatusCode(500, "An error occurred while reporting the event");
            }
        }

        [HttpPost("event-manager/{eventManagerId}")]
        [Authorize]
        public async Task<IActionResult> ReportEventManager(string eventManagerId, [FromBody] ReportDto reportDto)
        {
            try
            {
                var reporterId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(reporterId))
                {
                    return Unauthorized();
                }

                var result = await _reportService.ReportEventManagerAsync(eventManagerId, reportDto, reporterId);
                if (result.Flag)
                {
                    await _hubContext.Clients.All.SendAsync("OnReportCreated", result.Data);
                }
                return Ok(result);
            }
            catch (Exception ex)
            {
                return StatusCode(500, "An error occurred while reporting the event manager");
            }
        }

        [HttpPost("comment/{commentId}")]
        [Authorize]
        public async Task<IActionResult> ReportComment(Guid commentId, [FromBody] ReportDto reportDto)
        {
            try
            {
                var reporterId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(reporterId))
                {
                    return Unauthorized();
                }

                var result = await _reportService.ReportCommentAsync(commentId, reportDto, reporterId);
                if (result.Flag)
                {
                    await _hubContext.Clients.All.SendAsync("OnReportCreated", result.Data);
                }
                return Ok(result);
            }
            catch (Exception ex)
            {
                return StatusCode(500, "An error occurred while reporting the comment");
            }
        }

        [HttpPost("news/{newsId}")]
        [Authorize]
        public async Task<IActionResult> ReportNews(Guid newsId, [FromBody] ReportDto reportDto)
        {
            try
            {
                var reporterId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(reporterId))
                {
                    return Unauthorized();
                }

                var result = await _reportService.ReportNewsAsync(newsId, reportDto, reporterId);
                if (result.Flag)
                {
                    await _hubContext.Clients.All.SendAsync("OnReportCreated", result.Data);
                }
                return Ok(result);
            }
            catch (Exception ex)
            {
                return StatusCode(500, "An error occurred while reporting the news");
            }
        }

        [HttpGet("target/{targetId}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetReportsByTargetId(string targetId, [FromQuery] SharedPref.Enums.ReportTargetType targetType)
        {
            try
            {
                var result = await _reportService.GetReportsByTargetIdAsync(targetId, targetType);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return StatusCode(500, "An error occurred while retrieving reports");
            }
        }

        [HttpGet("my-reports")]
        [Authorize]
        public async Task<IActionResult> GetMyReports([FromQuery] PaginationRequestDto pagination)
        {
            try
            {
                var reporterId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(reporterId))
                {
                    return Unauthorized();
                }

                var result = await _reportService.GetReportsByReporterIdAsync(reporterId, pagination);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return StatusCode(500, "An error occurred while retrieving reports");
            }
        }

        [HttpGet("allReports")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponse<PaginatedResponseDto<ReportResponseDto>>>> GetAllReports(
            [FromQuery] string? searchTerm,
            [FromQuery] string? targetId,
            [FromQuery] SharedPref.Enums.ReportTargetType? targetType,
            [FromQuery] string? reporterId,
            [FromQuery] string? reason,
            [FromQuery] SharedPref.Enums.ReportStatus? status,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 10,
            [FromQuery] string? sortBy = null,
            [FromQuery] bool sortDescending = true)
        {
            try
            {
                // Create filter DTO
                var filter = new ReportFilterDto
                {
                    SearchTerm = searchTerm,
                    TargetId = targetId,
                    TargetType = targetType,
                    ReporterId = reporterId,
                    Reason = reason,
                    Status = status,
                    Page = page,
                    PageSize = pageSize,
                    SortBy = sortBy,
                    SortDescending = sortDescending
                };

                var result = await _reportService.GetReportsWithFilterAsync(filter);
                
                // Send SignalR notification
                await _hubContext.Clients.All.SendAsync("OnReportListFetched", new { 
                    totalItems = result.Data?.TotalItems ?? 0,
                    currentPage = result.Data?.CurrentPage ?? 1
                });
                
                return Ok(result);
            }
            catch (Exception ex)
            {
                return StatusCode(500, "An error occurred while retrieving reports");
            }
        }

        [HttpGet("pending")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponse<PaginatedResponseDto<ReportResponseDto>>>> GetPendingReports(
            [FromQuery] string? searchTerm,
            [FromQuery] string? targetId,
            [FromQuery] SharedPref.Enums.ReportTargetType? targetType,
            [FromQuery] string? reporterId,
            [FromQuery] string? reason,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 10,
            [FromQuery] string? sortBy = null,
            [FromQuery] bool sortDescending = true)
        {
            try
            {
                // Create filter DTO with status = Pending
                var filter = new ReportFilterDto
                {
                    SearchTerm = searchTerm,
                    TargetId = targetId,
                    TargetType = targetType,
                    ReporterId = reporterId,
                    Reason = reason,
                    Status = SharedPref.Enums.ReportStatus.Pending,
                    Page = page,
                    PageSize = pageSize,
                    SortBy = sortBy,
                    SortDescending = sortDescending
                };

                var result = await _reportService.GetReportsWithFilterAsync(filter);
                
                // Send SignalR notification
                await _hubContext.Clients.All.SendAsync("OnPendingReportListFetched", new { 
                    totalItems = result.Data?.TotalItems ?? 0,
                    currentPage = result.Data?.CurrentPage ?? 1
                });
                
                return Ok(result);
            }
            catch (Exception ex)
            {
                return StatusCode(500, "An error occurred while retrieving reports");
            }
        }

        [HttpGet("resolved")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponse<PaginatedResponseDto<ReportResponseDto>>>> GetResolvedReports(
            [FromQuery] string? searchTerm,
            [FromQuery] string? targetId,
            [FromQuery] SharedPref.Enums.ReportTargetType? targetType,
            [FromQuery] string? reporterId,
            [FromQuery] string? reason,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 10,
            [FromQuery] string? sortBy = null,
            [FromQuery] bool sortDescending = true)
        {
            try
            {
                // Create filter DTO with status = Resolved
                var filter = new ReportFilterDto
                {
                    SearchTerm = searchTerm,
                    TargetId = targetId,
                    TargetType = targetType,
                    ReporterId = reporterId,
                    Reason = reason,
                    Status = SharedPref.Enums.ReportStatus.Resolved,
                    Page = page,
                    PageSize = pageSize,
                    SortBy = sortBy,
                    SortDescending = sortDescending
                };

                var result = await _reportService.GetReportsWithFilterAsync(filter);
                
                // Send SignalR notification
                await _hubContext.Clients.All.SendAsync("OnResolvedReportListFetched", new { 
                    totalItems = result.Data?.TotalItems ?? 0,
                    currentPage = result.Data?.CurrentPage ?? 1
                });
                
                return Ok(result);
            }
            catch (Exception ex)
            {
                return StatusCode(500, "An error occurred while retrieving reports");
            }
        }

        [HttpGet("rejected")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponse<PaginatedResponseDto<ReportResponseDto>>>> GetRejectedReports([FromQuery] PaginationRequestDto pagination)
        {
            try
            {
                var result = await _reportService.GetRejectedReportsAsync(pagination);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return StatusCode(500, "An error occurred while retrieving reports");
            }
        }

        public class UpdateReportStatusDto
        {
            public string Note { get; set; } = null!;
        }

        [HttpPut("{reportId}/resolve")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> ResolveReport(Guid reportId, [FromBody] UpdateReportStatusDto dto)
        {
            var result = await _reportService.ResolveReportAsync(reportId, dto.Note);
            if (result.Flag)
            {
                // Gửi thông báo cho admin (tất cả)
                await _hubContext.Clients.All.SendAsync("OnReportStatusChanged", result.Data);
                
                // Gửi thông báo cho user đã tạo báo cáo
                await _hubContext.Clients.Group($"User_{result.Data?.ReporterId}")
                    .SendAsync("OnMyReportStatusChanged", new {
                        ReportId = result.Data?.ReportId,
                        Status = "Resolved",
                        Note = dto.Note,
                        UpdatedAt = DateTime.UtcNow,
                        TargetType = result.Data?.TargetType.ToString(),
                        TargetId = result.Data?.TargetId,
                        Reason = result.Data?.Reason
                    });
            }
            if (!result.Flag)
            {
                return BadRequest(result);
            }
            return Ok(result);
        }

        [HttpPut("{reportId}/reject")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> RejectReport(Guid reportId, [FromBody] UpdateReportStatusDto dto)
        {
            var result = await _reportService.RejectReportAsync(reportId, dto.Note);
            if (result.Flag)
            {
                // Gửi thông báo cho admin (tất cả)
                await _hubContext.Clients.All.SendAsync("OnReportStatusChanged", result.Data);
                
                // Gửi thông báo cho user đã tạo báo cáo
                await _hubContext.Clients.Group($"User_{result.Data?.ReporterId}")
                    .SendAsync("OnMyReportStatusChanged", new {
                        ReportId = result.Data?.ReportId,
                        Status = "Rejected",
                        Note = dto.Note,
                        UpdatedAt = DateTime.UtcNow,
                        TargetType = result.Data?.TargetType.ToString(),
                        TargetId = result.Data?.TargetId,
                        Reason = result.Data?.Reason
                    });
            }
            if (!result.Flag)
            {
                return BadRequest(result);
            }
            return Ok(result);
        }

        [HttpGet("events")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetEventReports()
        {
            var result = await _reportService.GetReportsByTargetIdAsync(string.Empty, SharedPref.Enums.ReportTargetType.Event);
            return Ok(result);
        }

        [HttpGet("comments")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetCommentReports()
        {
            var result = await _reportService.GetReportsByTargetIdAsync(string.Empty, SharedPref.Enums.ReportTargetType.Comment);
            return Ok(result);
        }

        [HttpGet("news")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetNewsReports()
        {
            var result = await _reportService.GetReportsByTargetIdAsync(string.Empty, SharedPref.Enums.ReportTargetType.News);
            return Ok(result);
        }

        [HttpGet("event-managers")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetEventManagerReports()
        {
            var result = await _reportService.GetReportsByTargetIdAsync(string.Empty, SharedPref.Enums.ReportTargetType.EventManager);
            return Ok(result);
        }

        [HttpDelete("{reportId}")]
        [Authorize]
        public async Task<IActionResult> DeleteReport(Guid reportId)
        {
            // Lấy userId từ token
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            var isAdmin = User.IsInRole("Admin");
            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized();
            }
            var result = await _reportService.DeleteReportAsync(reportId, userId, isAdmin);
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }
    }
} 