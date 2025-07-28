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
                // Convert accountId to userId
                var user = await GetUserByAccountId(reporterId);
                if (user == null)
                {
                    return ApiResponse<ReportResponseDto>.Fail(404, "User not found for the given account ID.");
                }

                var report = new Report
                {
                    ReportId = Guid.NewGuid(),
                    TargetId = eventId.ToString(),
                    TargetType = Data.Mongo.Entities.ReportTargetType.Event,
                    ReporterId = user.UserId.ToString(),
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
                // Convert accountId to userId
                var user = await GetUserByAccountId(reporterId);
                if (user == null)
                {
                    return ApiResponse<ReportResponseDto>.Fail(404, "User not found for the given account ID.");
                }

                var report = new Report
                {
                    ReportId = Guid.NewGuid(),
                    TargetId = eventManagerId,
                    TargetType = Data.Mongo.Entities.ReportTargetType.EventManager,
                    ReporterId = user.UserId.ToString(),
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
                // Convert accountId to userId
                var user = await GetUserByAccountId(reporterId);
                if (user == null)
                {
                    return ApiResponse<ReportResponseDto>.Fail(404, "User not found for the given account ID.");
                }

                var report = new Report
                {
                    ReportId = Guid.NewGuid(),
                    TargetId = commentId.ToString(),
                    TargetType = Data.Mongo.Entities.ReportTargetType.Comment,
                    ReporterId = user.UserId.ToString(),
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
                // Convert accountId to userId
                var user = await GetUserByAccountId(reporterId);
                if (user == null)
                {
                    return ApiResponse<ReportResponseDto>.Fail(404, "User not found for the given account ID.");
                }

                var report = new Report
                {
                    ReportId = Guid.NewGuid(),
                    TargetId = newsId.ToString(),
                    TargetType = Data.Mongo.Entities.ReportTargetType.News,
                    ReporterId = user.UserId.ToString(),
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
                _logger.LogError(ex, "An error occurred while creating the report for news {NewsId}", newsId);
                return ApiResponse<ReportResponseDto>.Fail(500, "An error occurred while creating the report.");
            }
        }

        public async Task<ApiResponse<ReportResponseDto>> GetReportByIdAsync(Guid reportId)
        {
            try
            {
                var report = await _reportRepository.GetReportByIdAsync(reportId);
                if (report == null)
                {
                    return ApiResponse<ReportResponseDto>.Fail(404, "Report not found");
                }
                
                var dto = await MapToReportResponseDtoWithDetailsAsync(report);
                return ApiResponse<ReportResponseDto>.Success(dto);
            }
            catch (Exception ex)
            {
                return ApiResponse<ReportResponseDto>.Fail(500, "An error occurred while retrieving the report.");
            }
        }

        public async Task<ApiResponse<List<ReportResponseDto>>> GetReportsByTargetIdAsync(string targetId, SharedPref.Enums.ReportTargetType targetType)
        {
            try
            {
                var dbTargetType = (Data.Mongo.Entities.ReportTargetType)targetType;
                var reports = await _reportRepository.GetReportsByTargetIdAsync(targetId, dbTargetType);
                var reportDtos = new List<ReportResponseDto>();
                
                foreach (var report in reports)
                {
                    var dto = await MapToReportResponseDtoWithDetailsAsync(report);
                    reportDtos.Add(dto);
                }
                
                return ApiResponse<List<ReportResponseDto>>.Success(reportDtos);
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
                var reportDtos = new List<ReportResponseDto>();
                
                foreach (var report in reports)
                {
                    var dto = await MapToReportResponseDtoWithDetailsAsync(report);
                    reportDtos.Add(dto);
                }
                
                var paginatedReports = reportDtos
                    .Skip((pagination.Page - 1) * pagination.PageSize)
                    .Take(pagination.PageSize)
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
                var reportDtos = new List<ReportResponseDto>();
                
                foreach (var report in reports)
                {
                    var dto = await MapToReportResponseDtoWithDetailsAsync(report);
                    reportDtos.Add(dto);
                }
                
                var paginatedReports = reportDtos
                    .Skip((pagination.Page - 1) * pagination.PageSize)
                    .Take(pagination.PageSize)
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
                var reportDtos = new List<ReportResponseDto>();
                
                foreach (var report in reports)
                {
                    var dto = await MapToReportResponseDtoWithDetailsAsync(report);
                    reportDtos.Add(dto);
                }
                
                var paginatedReports = reportDtos
                    .Skip((pagination.Page - 1) * pagination.PageSize)
                    .Take(pagination.PageSize)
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
                var reportDtos = new List<ReportResponseDto>();
                
                foreach (var report in reports)
                {
                    var dto = await MapToReportResponseDtoWithDetailsAsync(report);
                    reportDtos.Add(dto);
                }
                
                var paginatedReports = reportDtos
                    .Skip((pagination.Page - 1) * pagination.PageSize)
                    .Take(pagination.PageSize)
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
                var reportDtos = new List<ReportResponseDto>();
                
                foreach (var report in reports)
                {
                    var dto = await MapToReportResponseDtoWithDetailsAsync(report);
                    reportDtos.Add(dto);
                }
                
                var paginatedReports = reportDtos
                    .Skip((pagination.Page - 1) * pagination.PageSize)
                    .Take(pagination.PageSize)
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
                var dto = await MapToReportResponseDtoWithDetailsAsync(updatedReport);
                return ApiResponse<ReportResponseDto>.Success(dto);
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
                var dto = await MapToReportResponseDtoWithDetailsAsync(updatedReport);
                return ApiResponse<ReportResponseDto>.Success(dto);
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

        public async Task<User?> GetUserByAccountId(string accountId)
        {
            return await _reportRepository.GetUserByAccountId(accountId);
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

        private async Task<ReportResponseDto> MapToReportResponseDtoWithDetailsAsync(Report report)
        {
            var dto = MapToReportResponseDto(report);
            
            // Populate TargetName
            dto.TargetName = await _reportRepository.GetTargetNameAsync(report.TargetId, report.TargetType);
            
            // Populate ReporterName
            dto.ReporterName = await _reportRepository.GetReporterNameAsync(report.ReporterId);
            
            return dto;
        }
    }
} 