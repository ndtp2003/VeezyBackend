using Data.Mongo.Entities;
using FeedbackService.Application.DTOs.Requests;
using FeedbackService.Application.DTOs.Responses;
using FeedbackService.Application.Common;
using FeedbackService.Application.Interfaces;
using Microsoft.Extensions.Logging;

namespace FeedbackService.Infrastructure.Services
{
    public class ReportService : IReportService
    {
        private readonly IReportRepository _reportRepository;
        private readonly INotificationService _notificationService;
        private readonly ILogger<ReportService> _logger;

        public ReportService(IReportRepository reportRepository, INotificationService notificationService, ILogger<ReportService> logger)
        {
            _reportRepository = reportRepository;
            _notificationService = notificationService;
            _logger = logger;
        }

        public async Task<ApiResponse<ReportResponseDto>> ReportEventAsync(Guid eventId, ReportDto reportDto, string reporterId)
        {
            try
            {
                var report = new Report
                {
                    ReportId = Guid.NewGuid(),
                    TargetId = eventId.ToString(),
                    TargetType = Data.Mongo.Entities.ReportTargetType.Event,
                    ReporterId = reporterId,
                    Reason = reportDto.Reason,
                    Description = reportDto.Description,
                    Status = Data.Mongo.Entities.ReportStatus.Pending,
                    CreatedAt = DateTime.UtcNow
                };

                var result = await _reportRepository.CreateReportAsync(report);

                // Send notification to admin
                try
                {
                    _logger.LogInformation("[ReportEventAsync] Sending notification to admin about new report");
                    var notificationResult = await _notificationService.SendAdminNewReportNotificationAsync(
                        reporterId,
                        "Event",
                        eventId,
                        reportDto.Reason
                    );

                    if (!notificationResult.Flag)
                    {
                        _logger.LogWarning("[ReportEventAsync] Failed to send notification to admin. Error: {Error}", notificationResult.Message);
                        // Don't return error here as the report was created successfully
                    }
                    else
                    {
                        _logger.LogInformation("[ReportEventAsync] Successfully sent notification to admin");
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "[ReportEventAsync] Error sending notification to admin");
                    // Don't return error here as the report was created successfully
                }

                return ApiResponse<ReportResponseDto>.Success(MapToReportResponseDto(result));
            }
            catch (Exception ex)
            {
                return ApiResponse<ReportResponseDto>.Fail(500, "An error occurred while creating the report.");
            }
        }

        public async Task<ApiResponse<ReportResponseDto>> ReportEventManagerAsync(string eventManagerId, ReportDto reportDto, string reporterId)
        {
            try
            {
                var report = new Report
                {
                    ReportId = Guid.NewGuid(),
                    TargetId = eventManagerId,
                    TargetType = Data.Mongo.Entities.ReportTargetType.EventManager,
                    ReporterId = reporterId,
                    Reason = reportDto.Reason,
                    Description = reportDto.Description,
                    Status = Data.Mongo.Entities.ReportStatus.Pending,
                    CreatedAt = DateTime.UtcNow
                };

                var result = await _reportRepository.CreateReportAsync(report);

                // Send notification to admin
                try
                {
                    _logger.LogInformation("[ReportEventManagerAsync] Sending notification to admin about new report");
                    var notificationResult = await _notificationService.SendAdminNewReportNotificationAsync(
                        reporterId,
                        "Event Manager",
                        Guid.Parse(eventManagerId),
                        reportDto.Reason
                    );

                    if (!notificationResult.Flag)
                    {
                        _logger.LogWarning("[ReportEventManagerAsync] Failed to send notification to admin. Error: {Error}", notificationResult.Message);
                        // Don't return error here as the report was created successfully
                    }
                    else
                    {
                        _logger.LogInformation("[ReportEventManagerAsync] Successfully sent notification to admin");
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "[ReportEventManagerAsync] Error sending notification to admin");
                    // Don't return error here as the report was created successfully
                }

                return ApiResponse<ReportResponseDto>.Success(MapToReportResponseDto(result));
            }
            catch (Exception ex)
            {
                return ApiResponse<ReportResponseDto>.Fail(500, "An error occurred while creating the report.");
            }
        }

        public async Task<ApiResponse<ReportResponseDto>> ReportCommentAsync(Guid commentId, ReportDto reportDto, string reporterId)
        {
            try
            {
                var report = new Report
                {
                    ReportId = Guid.NewGuid(),
                    TargetId = commentId.ToString(),
                    TargetType = Data.Mongo.Entities.ReportTargetType.Comment,
                    ReporterId = reporterId,
                    Reason = reportDto.Reason,
                    Description = reportDto.Description,
                    Status = Data.Mongo.Entities.ReportStatus.Pending,
                    CreatedAt = DateTime.UtcNow
                };

                var result = await _reportRepository.CreateReportAsync(report);

                // Send notification to admin
                try
                {
                    _logger.LogInformation("[ReportCommentAsync] Sending notification to admin about new report");
                    var notificationResult = await _notificationService.SendAdminNewReportNotificationAsync(
                        reporterId,
                        "Comment",
                        commentId,
                        reportDto.Reason
                    );

                    if (!notificationResult.Flag)
                    {
                        _logger.LogWarning("[ReportCommentAsync] Failed to send notification to admin. Error: {Error}", notificationResult.Message);
                        // Don't return error here as the report was created successfully
                    }
                    else
                    {
                        _logger.LogInformation("[ReportCommentAsync] Successfully sent notification to admin");
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "[ReportCommentAsync] Error sending notification to admin");
                    // Don't return error here as the report was created successfully
                }

                return ApiResponse<ReportResponseDto>.Success(MapToReportResponseDto(result));
            }
            catch (Exception ex)
            {
                return ApiResponse<ReportResponseDto>.Fail(500, "An error occurred while creating the report.");
            }
        }

        public async Task<ApiResponse<ReportResponseDto>> ReportNewsAsync(Guid newsId, ReportDto reportDto, string reporterId)
        {
            try
            {
                var report = new Report
                {
                    ReportId = Guid.NewGuid(),
                    TargetId = newsId.ToString(),
                    TargetType = Data.Mongo.Entities.ReportTargetType.News,
                    ReporterId = reporterId,
                    Reason = reportDto.Reason,
                    Description = reportDto.Description,
                    Status = Data.Mongo.Entities.ReportStatus.Pending,
                    CreatedAt = DateTime.UtcNow
                };

                var result = await _reportRepository.CreateReportAsync(report);

                // Send notification to admin
                try
                {
                    _logger.LogInformation("[ReportNewsAsync] Sending notification to admin about new report");
                    var notificationResult = await _notificationService.SendAdminNewReportNotificationAsync(
                        reporterId,
                        "News",
                        newsId,
                        reportDto.Reason
                    );

                    if (!notificationResult.Flag)
                    {
                        _logger.LogWarning("[ReportNewsAsync] Failed to send notification to admin. Error: {Error}", notificationResult.Message);
                        // Don't return error here as the report was created successfully
                    }
                    else
                    {
                        _logger.LogInformation("[ReportNewsAsync] Successfully sent notification to admin");
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "[ReportNewsAsync] Error sending notification to admin");
                    // Don't return error here as the report was created successfully
                }

                return ApiResponse<ReportResponseDto>.Success(MapToReportResponseDto(result));
            }
            catch (Exception ex)
            {
                return ApiResponse<ReportResponseDto>.Fail(500, "An error occurred while creating the report.");
            }
        }

        public async Task<ApiResponse<List<ReportResponseDto>>> GetReportsByTargetIdAsync(string targetId, Data.Mongo.Entities.ReportTargetType targetType)
        {
            try
            {
                var reports = await _reportRepository.GetReportsByTargetIdAsync(targetId, targetType);
                return ApiResponse<List<ReportResponseDto>>.Success(reports.Select(MapToReportResponseDto).ToList());
            }
            catch (Exception ex)
            {
                return ApiResponse<List<ReportResponseDto>>.Fail(500, "An error occurred while retrieving reports.");
            }
        }

        public async Task<ApiResponse<List<ReportResponseDto>>> GetReportsByReporterIdAsync(string reporterId)
        {
            try
            {
                var reports = await _reportRepository.GetReportsByReporterIdAsync(reporterId);
                return ApiResponse<List<ReportResponseDto>>.Success(reports.Select(MapToReportResponseDto).ToList());
            }
            catch (Exception ex)
            {
                return ApiResponse<List<ReportResponseDto>>.Fail(500, "An error occurred while retrieving reports.");
            }
        }

        public async Task<ApiResponse<List<ReportResponseDto>>> GetAllReportsAsync()
        {
            try
            {
                var reports = await _reportRepository.GetAllReportsAsync();
                return ApiResponse<List<ReportResponseDto>>.Success(reports.Select(MapToReportResponseDto).ToList());
            }
            catch (Exception ex)
            {
                return ApiResponse<List<ReportResponseDto>>.Fail(500, "An error occurred while retrieving reports.");
            }
        }

        public async Task<ApiResponse<ReportResponseDto>> UpdateReportStatusAsync(Guid reportId, Data.Mongo.Entities.ReportStatus status)
        {
            try
            {
                var report = await _reportRepository.UpdateReportStatusAsync(reportId, status);
                return ApiResponse<ReportResponseDto>.Success(MapToReportResponseDto(report));
            }
            catch (Exception ex)
            {
                return ApiResponse<ReportResponseDto>.Fail(500, "An error occurred while updating report status.");
            }
        }

        private ReportResponseDto MapToReportResponseDto(Report report)
        {
            return new ReportResponseDto
            {
                ReportId = report.ReportId,
                TargetId = report.TargetId,
                TargetType = report.TargetType,
                ReporterId = report.ReporterId,
                Reason = report.Reason,
                Description = report.Description,
                Status = report.Status,
                CreatedAt = report.CreatedAt,
                UpdatedAt = report.UpdatedAt
            };
        }
    }
} 