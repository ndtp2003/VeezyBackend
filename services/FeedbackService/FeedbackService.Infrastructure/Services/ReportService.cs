using Data.Mongo.Entities;
using FeedbackService.Application.DTOs.Requests;
using FeedbackService.Application.DTOs.Responses;
using FeedbackService.Application.Common;
using FeedbackService.Application.Interfaces;
using Microsoft.Extensions.Logging;
using SharedPref.Enums;

namespace FeedbackService.Infrastructure.Services
{
    public class ReportService : IReportService
    {
        private readonly IReportRepository _reportRepository;
        private readonly ILogger<ReportService> _logger;

        public ReportService(IReportRepository reportRepository, ILogger<ReportService> logger)
        {
            _reportRepository = reportRepository;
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

                return ApiResponse<ReportResponseDto>.Success(MapToReportResponseDto(result));
            }
            catch (Exception ex)
            {
                return ApiResponse<ReportResponseDto>.Fail(500, "An error occurred while creating the report.");
            }
        }

        public async Task<ApiResponse<List<ReportResponseDto>>> GetReportsByTargetIdAsync(string targetId, SharedPref.Enums.ReportTargetType targetType)
        {
            try
            {
                var dbTargetType = (Data.Mongo.Entities.ReportTargetType)targetType;
                var reports = await _reportRepository.GetReportsByTargetIdAsync(targetId, dbTargetType);
                return ApiResponse<List<ReportResponseDto>>.Success(reports.Select(MapToReportResponseDto).ToList());
            }
            catch (Exception ex)
            {
                return ApiResponse<List<ReportResponseDto>>.Fail(500, "An error occurred while retrieving reports.");
            }
        }

        public async Task<ApiResponse<PaginatedResponseDto<ReportResponseDto>>> GetReportsByReporterIdAsync(string reporterId, PaginationRequestDto pagination)
        {
            try
            {
                var reports = await _reportRepository.GetReportsByReporterIdAsync(reporterId);
                var paginatedReports = reports
                    .Skip((pagination.Page - 1) * pagination.PageSize)
                    .Take(pagination.PageSize)
                    .Select(MapToReportResponseDto)
                    .ToList();
                return ApiResponse<PaginatedResponseDto<ReportResponseDto>>.Success(
                    new PaginatedResponseDto<ReportResponseDto>(paginatedReports, pagination.Page, pagination.PageSize, reports.Count));
            }
            catch (Exception ex)
            {
                return ApiResponse<PaginatedResponseDto<ReportResponseDto>>.Fail(500, "An error occurred while retrieving reports.");
            }
        }

        public async Task<ApiResponse<PaginatedResponseDto<ReportResponseDto>>> GetAllReportsAsync(PaginationRequestDto pagination)
        {
            try
            {
                var reports = await _reportRepository.GetAllReportsAsync();
                var paginatedReports = reports
                    .Skip((pagination.Page - 1) * pagination.PageSize)
                    .Take(pagination.PageSize)
                    .Select(MapToReportResponseDto)
                    .ToList();
                return ApiResponse<PaginatedResponseDto<ReportResponseDto>>.Success(
                    new PaginatedResponseDto<ReportResponseDto>(paginatedReports, pagination.Page, pagination.PageSize, reports.Count));
            }
            catch (Exception ex)
            {
                return ApiResponse<PaginatedResponseDto<ReportResponseDto>>.Fail(500, "An error occurred while retrieving reports.");
            }
        }

        public async Task<ApiResponse<PaginatedResponseDto<ReportResponseDto>>> GetPendingReportsAsync(PaginationRequestDto pagination)
        {
            try
            {
                var reports = await _reportRepository.GetReportsByStatusAsync(Data.Mongo.Entities.ReportStatus.Pending);
                var paginatedReports = reports
                    .Skip((pagination.Page - 1) * pagination.PageSize)
                    .Take(pagination.PageSize)
                    .Select(MapToReportResponseDto)
                    .ToList();
                return ApiResponse<PaginatedResponseDto<ReportResponseDto>>.Success(
                    new PaginatedResponseDto<ReportResponseDto>(paginatedReports, pagination.Page, pagination.PageSize, reports.Count));
            }
            catch (Exception ex)
            {
                return ApiResponse<PaginatedResponseDto<ReportResponseDto>>.Fail(500, "An error occurred while retrieving pending reports.");
            }
        }

        public async Task<ApiResponse<PaginatedResponseDto<ReportResponseDto>>> GetResolvedReportsAsync(PaginationRequestDto pagination)
        {
            try
            {
                var reports = await _reportRepository.GetReportsByStatusAsync(Data.Mongo.Entities.ReportStatus.Resolved);
                var paginatedReports = reports
                    .Skip((pagination.Page - 1) * pagination.PageSize)
                    .Take(pagination.PageSize)
                    .Select(MapToReportResponseDto)
                    .ToList();
                return ApiResponse<PaginatedResponseDto<ReportResponseDto>>.Success(
                    new PaginatedResponseDto<ReportResponseDto>(paginatedReports, pagination.Page, pagination.PageSize, reports.Count));
            }
            catch (Exception ex)
            {
                return ApiResponse<PaginatedResponseDto<ReportResponseDto>>.Fail(500, "An error occurred while retrieving resolved reports.");
            }
        }

        public async Task<ApiResponse<PaginatedResponseDto<ReportResponseDto>>> GetRejectedReportsAsync(PaginationRequestDto pagination)
        {
            try
            {
                var reports = await _reportRepository.GetReportsByStatusAsync(Data.Mongo.Entities.ReportStatus.Rejected);
                var paginatedReports = reports
                    .Skip((pagination.Page - 1) * pagination.PageSize)
                    .Take(pagination.PageSize)
                    .Select(MapToReportResponseDto)
                    .ToList();
                return ApiResponse<PaginatedResponseDto<ReportResponseDto>>.Success(
                    new PaginatedResponseDto<ReportResponseDto>(paginatedReports, pagination.Page, pagination.PageSize, reports.Count));
            }
            catch (Exception ex)
            {
                return ApiResponse<PaginatedResponseDto<ReportResponseDto>>.Fail(500, "An error occurred while retrieving rejected reports.");
            }
        }

        public async Task<ApiResponse<ReportResponseDto>> ResolveReportAsync(Guid reportId, string note)
        {
            try
            {
                var report = await _reportRepository.GetReportByIdAsync(reportId);
                if (report == null)
                {
                    return ApiResponse<ReportResponseDto>.Fail(404, "Report not found");
                }
                var updatedReport = await _reportRepository.UpdateReportStatusAndNoteAsync(reportId, Data.Mongo.Entities.ReportStatus.Resolved, note);
                return ApiResponse<ReportResponseDto>.Success(MapToReportResponseDto(updatedReport));
            }
            catch (Exception ex)
            {
                return ApiResponse<ReportResponseDto>.Fail(500, "An error occurred while resolving report.");
            }
        }

        public async Task<ApiResponse<ReportResponseDto>> RejectReportAsync(Guid reportId, string note)
        {
            try
            {
                var report = await _reportRepository.GetReportByIdAsync(reportId);
                if (report == null)
                {
                    return ApiResponse<ReportResponseDto>.Fail(404, "Report not found");
                }
                var updatedReport = await _reportRepository.UpdateReportStatusAndNoteAsync(reportId, Data.Mongo.Entities.ReportStatus.Rejected, note);
                return ApiResponse<ReportResponseDto>.Success(MapToReportResponseDto(updatedReport));
            }
            catch (Exception ex)
            {
                return ApiResponse<ReportResponseDto>.Fail(500, "An error occurred while rejecting report.");
            }
        }

        public async Task<ApiResponse<bool>> DeleteReportAsync(Guid reportId, string userId, bool isAdmin)
        {
            var report = await _reportRepository.GetReportByIdAsync(reportId);
            if (report == null)
            {
                return ApiResponse<bool>.Fail(404, "Report not found");
            }
            if (!isAdmin && report.ReporterId != userId)
            {
                return ApiResponse<bool>.Fail(403, "You are not allowed to delete this report");
            }
            var deleted = await _reportRepository.DeleteReportAsync(reportId);
            if (!deleted)
            {
                return ApiResponse<bool>.Fail(500, "Failed to delete report");
            }
            return ApiResponse<bool>.Success(true);
        }

        private ReportResponseDto MapToReportResponseDto(Report report)
        {
            return new ReportResponseDto
            {
                ReportId = report.ReportId,
                TargetId = report.TargetId,
                TargetType = (SharedPref.Enums.ReportTargetType)report.TargetType,
                ReporterId = report.ReporterId,
                Reason = report.Reason,
                Description = report.Description,
                Status = (SharedPref.Enums.ReportStatus)report.Status,
                CreatedAt = report.CreatedAt,
                UpdatedAt = report.UpdatedAt,
                Note = report.Note
            };
        }
    }
} 