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

namespace FeedbackService.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ReportController : ControllerBase
    {
        private readonly IReportService _reportService;
        private readonly ILogger<ReportController> _logger;

        public ReportController(IReportService reportService, ILogger<ReportController> logger)
        {
            _reportService = reportService;
            _logger = logger;
        }

        [HttpPost("event/{eventId}")]
        [Authorize]
        public async Task<IActionResult> ReportEvent(Guid eventId, [FromBody] ReportDto reportDto)
        {
            try
            {
                _logger.LogInformation("[ReportEvent] Start. EventId: {EventId}, ReportDto: {ReportDto}", 
                    eventId, JsonSerializer.Serialize(reportDto));

                var reporterId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(reporterId))
                {
                    return Unauthorized();
                }

                var result = await _reportService.ReportEventAsync(eventId, reportDto, reporterId);
                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[ReportEvent] Error occurred while reporting event");
                return StatusCode(500, "An error occurred while reporting the event");
            }
        }

        [HttpPost("event-manager/{eventManagerId}")]
        [Authorize]
        public async Task<IActionResult> ReportEventManager(string eventManagerId, [FromBody] ReportDto reportDto)
        {
            try
            {
                _logger.LogInformation("[ReportEventManager] Start. EventManagerId: {EventManagerId}, ReportDto: {ReportDto}", 
                    eventManagerId, JsonSerializer.Serialize(reportDto));

                var reporterId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(reporterId))
                {
                    return Unauthorized();
                }

                var result = await _reportService.ReportEventManagerAsync(eventManagerId, reportDto, reporterId);
                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[ReportEventManager] Error occurred while reporting event manager");
                return StatusCode(500, "An error occurred while reporting the event manager");
            }
        }

        [HttpPost("comment/{commentId}")]
        [Authorize]
        public async Task<IActionResult> ReportComment(Guid commentId, [FromBody] ReportDto reportDto)
        {
            try
            {
                _logger.LogInformation("[ReportComment] Start. CommentId: {CommentId}, ReportDto: {ReportDto}", 
                    commentId, JsonSerializer.Serialize(reportDto));

                var reporterId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(reporterId))
                {
                    return Unauthorized();
                }

                var result = await _reportService.ReportCommentAsync(commentId, reportDto, reporterId);
                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[ReportComment] Error occurred while reporting comment");
                return StatusCode(500, "An error occurred while reporting the comment");
            }
        }

        [HttpPost("news/{newsId}")]
        [Authorize]
        public async Task<IActionResult> ReportNews(Guid newsId, [FromBody] ReportDto reportDto)
        {
            try
            {
                _logger.LogInformation("[ReportNews] Start. NewsId: {NewsId}, ReportDto: {ReportDto}", 
                    newsId, JsonSerializer.Serialize(reportDto));

                var reporterId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(reporterId))
                {
                    return Unauthorized();
                }

                var result = await _reportService.ReportNewsAsync(newsId, reportDto, reporterId);
                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[ReportNews] Error occurred while reporting news");
                return StatusCode(500, "An error occurred while reporting the news");
            }
        }

        [HttpGet("target/{targetId}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetReportsByTargetId(string targetId, [FromQuery] SharedPref.Enums.ReportTargetType targetType)
        {
            try
            {
                var result = await _reportService.GetReportsByTargetIdAsync(targetId, (Data.Mongo.Entities.ReportTargetType)targetType);
                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[GetReportsByTargetId] Error occurred while retrieving reports");
                return StatusCode(500, "An error occurred while retrieving reports");
            }
        }

        [HttpGet("my-reports")]
        [Authorize]
        public async Task<IActionResult> GetMyReports()
        {
            try
            {
                var reporterId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(reporterId))
                {
                    return Unauthorized();
                }

                var result = await _reportService.GetReportsByReporterIdAsync(reporterId);
                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[GetMyReports] Error occurred while retrieving reports");
                return StatusCode(500, "An error occurred while retrieving reports");
            }
        }

        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetAllReports()
        {
            try
            {
                var result = await _reportService.GetAllReportsAsync();
                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[GetAllReports] Error occurred while retrieving reports");
                return StatusCode(500, "An error occurred while retrieving reports");
            }
        }

        [HttpPut("{reportId}/status")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> UpdateReportStatus(Guid reportId, [FromBody] SharedPref.Enums.ReportStatus status)
        {
            try
            {
                var result = await _reportService.UpdateReportStatusAsync(reportId, (Data.Mongo.Entities.ReportStatus)status);
                if (!result.Flag)
                {
                    return BadRequest(result);
                }
                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[UpdateReportStatus] Error occurred while updating report status");
                return StatusCode(500, "An error occurred while updating report status");
            }
        }

        [HttpGet("events")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetEventReports()
        {
            var result = await _reportService.GetReportsByTargetIdAsync(string.Empty, Data.Mongo.Entities.ReportTargetType.Event);
            return Ok(result);
        }

        [HttpGet("comments")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetCommentReports()
        {
            var result = await _reportService.GetReportsByTargetIdAsync(string.Empty, Data.Mongo.Entities.ReportTargetType.Comment);
            return Ok(result);
        }

        [HttpGet("news")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetNewsReports()
        {
            var result = await _reportService.GetReportsByTargetIdAsync(string.Empty, Data.Mongo.Entities.ReportTargetType.News);
            return Ok(result);
        }

        [HttpGet("event-managers")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetEventManagerReports()
        {
            var result = await _reportService.GetReportsByTargetIdAsync(string.Empty, Data.Mongo.Entities.ReportTargetType.EventManager);
            return Ok(result);
        }
    }
} 