using Data.Mongo.Entities;
using EventService.Application.DTOs.Requests;
using EventService.Application.DTOs.Responses;
using EventService.Application.Common;
using EventService.Application.Interfaces;
using EventService.Application.Mappings;
using EventService.Infrastructure.Repositories;
using NotificationService.Application.Interfaces;
using System.Text.Json;
using AutoMapper;
using EventService.Domain.Models;

namespace EventService.Infrastructure.Services
{
    public class NewsService : INewsService
    {
        private readonly INewsRepository _newsRepository;
        private readonly IEventRepository _eventRepository;
        private readonly INotificationService _notificationService;
        private readonly IMapper _mapper;

        public NewsService(INewsRepository newsRepository, IEventRepository eventRepository, INotificationService notificationService, IMapper mapper)
        {
            _newsRepository = newsRepository;
            _eventRepository = eventRepository;
            _notificationService = notificationService;
            _mapper = mapper;
        }

        public async Task<ApiResponse<NewsResponseDto>> CreateNewsAsync(CreateNewsDto newsDto)
        {
            try
            {
                // Log bắt đầu tạo bài viết
                Console.WriteLine($"[CreateNewsAsync] Start. newsDto: {{ Title: {newsDto.NewsTitle}, AuthorId: {newsDto.AuthorId}, EventId: {newsDto.EventId} }}");

                if (!string.IsNullOrWhiteSpace(newsDto.EventId))
                {
                    Guid eventId = Guid.Parse(newsDto.EventId);
                    var eventDetail = _eventRepository.GetEventByIdAsync(eventId);
                    if (eventDetail == null) {
                        Console.WriteLine($"[CreateNewsAsync] Event not found. EventId: {newsDto.EventId}");
                        return ApiResponse<NewsResponseDto>.Fail(404, $"Event with ID {newsDto.EventId} not found.");
                    }
                }

                // Kiểm tra accountId tồn tại
                var account = await _eventRepository.GetAccountByAccountId(newsDto.AuthorId);
                if (account == null)
                {
                    Console.WriteLine($"[CreateNewsAsync] Account not found. AccountId: {newsDto.AuthorId}");
                    return ApiResponse<NewsResponseDto>.Fail(404, $"Account with ID {newsDto.AuthorId} not found.");
                }
                Console.WriteLine($"[CreateNewsAsync] Account found. AccountId: {newsDto.AuthorId}");

                var news = new News
                {
                    NewsId = Guid.NewGuid(),
                    AuthorId = newsDto.AuthorId, // accountId
                    EventId = newsDto.EventId,
                    NewsTitle = newsDto.NewsTitle,
                    NewsDescription = newsDto.NewsDescription,
                    NewsContent = newsDto.NewsContent,
                    Status = true,
                    ImageUrl = string.IsNullOrWhiteSpace(newsDto.ImageUrl)
                        ? "https://oqijlbtsoeobnditrqxf.supabase.co/storage/v1/object/public/avatars/f2247cf7-105b-439d-a2a1-d7490fca53b1.jpg"
                        : newsDto.ImageUrl,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                };

                Console.WriteLine($"[CreateNewsAsync] Saving news to DB. NewsId: {news.NewsId}");
                var result = await _newsRepository.CreateNewsAsync(news);
                Console.WriteLine($"[CreateNewsAsync] News saved. NewsId: {news.NewsId}");

                // Gửi notification cho followers của event manager (accountId)
                if (!string.IsNullOrEmpty(newsDto.AuthorId))
                {
                    Guid eventManagerAccountId;
                    if (Guid.TryParse(newsDto.AuthorId, out eventManagerAccountId))
                    {
                        Console.WriteLine($"[CreateNewsAsync] Sending notification to followers. EventManagerAccountId: {eventManagerAccountId}");
                        await _notificationService.SendEventManagerNewPostNotificationAsync(
                            eventManagerAccountId,
                            news.NewsTitle,
                            news.NewsId
                        );
                        Console.WriteLine($"[CreateNewsAsync] Notification sent.");
                    }
                    else
                    {
                        Console.WriteLine($"[CreateNewsAsync] AuthorId is not a valid Guid: {newsDto.AuthorId}");
                    }
                }

                Console.WriteLine($"[CreateNewsAsync] Success. NewsId: {news.NewsId}");
                return ApiResponse<NewsResponseDto>.Success(NewsMappingProfile.MapToResponseDto(result));
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[CreateNewsAsync] Exception: {ex.Message}\n{ex.StackTrace}");
                return ApiResponse<NewsResponseDto>.Fail(500, "An error occurred while creating the news.");
            }
        }

        public async Task<ApiResponse<NewsResponseDto>> GetNewsByIdAsync(Guid newsId)
        {
            try
            {
                var news = await _newsRepository.GetNewsByIdAsync(newsId);
                if (news == null)
                    return ApiResponse<NewsResponseDto>.Fail(404, $"News with ID {newsId} not found.");

                return ApiResponse<NewsResponseDto>.Success(NewsMappingProfile.MapToResponseDto(news));
            }
            catch (Exception ex)
            {
                return ApiResponse<NewsResponseDto>.Fail(500, "An error occurred while retrieving the news.");
            }
        }

        public async Task<ApiResponse<PaginatedResponseDto<NewsResponseDto>>> GetAllNewsAsync(PaginationRequestDto pagination)
        {
            try
            {
                var news = await _newsRepository.GetAllNewsAsync();
                var paginatedNews = PaginateNews(news, pagination);
                return ApiResponse<PaginatedResponseDto<NewsResponseDto>>.Success(paginatedNews);
            }
            catch (Exception ex)
            {
                return ApiResponse<PaginatedResponseDto<NewsResponseDto>>.Fail(500, "An error occurred while retrieving approved news.");
            }
        }
        public async Task<ApiResponse<PaginatedResponseDto<NewsResponseDto>>> GetAllNewsActiveAsync(PaginationRequestDto pagination)
        {
            try
            {
                var news = await _newsRepository.GetAllNewsActiveAsync();
                var paginatedNews = PaginateNews(news, pagination);
                return ApiResponse<PaginatedResponseDto<NewsResponseDto>>.Success(paginatedNews);
            }
            catch (Exception ex)
            {
                return ApiResponse<PaginatedResponseDto<NewsResponseDto>>.Fail(500, "An error occurred while retrieving approved news.");
            }
        }
        public async Task<ApiResponse<PaginatedResponseDto<NewsResponseDto>>> GetAllNewsInactiveAsync(PaginationRequestDto pagination)
        {
            try
            {
                var news = await _newsRepository.GetAllNewsInactiveAsync();
                var paginatedNews = PaginateNews(news, pagination);
                return ApiResponse<PaginatedResponseDto<NewsResponseDto>>.Success(paginatedNews);
            }
            catch (Exception ex)
            {
                return ApiResponse<PaginatedResponseDto<NewsResponseDto>>.Fail(500, "An error occurred while retrieving approved news.");
            }
        }
        public async Task<ApiResponse<PaginatedResponseDto<NewsResponseDto>>> GetNewsByAuthorAsync(PaginationRequestDto pagination, string authorId)
        {
            try
            {
                var news = await _newsRepository.GetNewsByAuthorAsync(authorId);
                var paginatedNews = PaginateNews(news, pagination);
                return ApiResponse<PaginatedResponseDto<NewsResponseDto>>.Success(paginatedNews);
            }
            catch (Exception ex)
            {
                return ApiResponse<PaginatedResponseDto<NewsResponseDto>>.Fail(500, "An error occurred while retrieving approved news.");
            }
        }
        public async Task<ApiResponse<PaginatedResponseDto<NewsResponseDto>>> GetNewsByEventAsync(PaginationRequestDto pagination, string eventId)
        {
            try
            {
                var news = await _newsRepository.GetNewsByEventAsync(eventId);
                var paginatedNews = PaginateNews(news, pagination);
                return ApiResponse<PaginatedResponseDto<NewsResponseDto>>.Success(paginatedNews);
            }
            catch (Exception ex)
            {
                return ApiResponse<PaginatedResponseDto<NewsResponseDto>>.Fail(500, "An error occurred while retrieving approved news.");
            }
        }
        public async Task<ApiResponse<PaginatedResponseDto<NewsResponseHomeDto>>> GetAllNewsHomeAsync(PaginationRequestDto pagination)
        {
            try
            {
                var news = await _newsRepository.GetAllNewsHomeAsync();
                var paginatedNews = PaginateNewsHome(news, pagination);
                return ApiResponse<PaginatedResponseDto<NewsResponseHomeDto>>.Success(paginatedNews);
            }
            catch (Exception ex)
            {
                return ApiResponse<PaginatedResponseDto<NewsResponseHomeDto>>.Fail(500, "An error occurred while retrieving approved news.");
            }
        }

        public async Task<ApiResponse<NewsResponseDto>> UpdateNewsAsync(Guid newsId, UpdateNewsDto newsDto)
        {
            try
            {
                var existingNews = await _newsRepository.GetNewsByIdAsync(newsId);
                if (existingNews == null)
                    return ApiResponse<NewsResponseDto>.Fail(404, $"News with ID {newsId} not found.");

                if (!string.IsNullOrWhiteSpace(newsDto.EventId))
                {
                    Guid eventId = Guid.Parse(newsDto.EventId);
                    var eventDetail = _eventRepository.GetEventByIdAsync(eventId);
                    if (eventDetail != null)
                    {
                        return ApiResponse<NewsResponseDto>.Fail(404, $"Event with ID {newsDto.EventId} not found.");
                    }
                }

                bool check = await _eventRepository.CheckUserExist(newsDto.AuthorId);
                if (!check)
                {
                    return ApiResponse<NewsResponseDto>.Fail(404, $"User with ID {newsDto.AuthorId} not found.");
                }

                existingNews.NewsDescription = newsDto.NewsDescription;
                existingNews.NewsContent = newsDto.NewsContent;
                existingNews.NewsTitle = newsDto.NewsTitle;
                existingNews.UpdatedAt = DateTime.UtcNow;
                existingNews.Status = newsDto.Status;
                existingNews.EventId = newsDto.EventId;


                var result = await _newsRepository.UpdateNewsAsync(existingNews);
                return ApiResponse<NewsResponseDto>.Success(NewsMappingProfile.MapToResponseDto(result));
            }
            catch (Exception ex)
            {
                return ApiResponse<NewsResponseDto>.Fail(500, "An error occurred while updating the news.");
            }
        }

        public async Task<ApiResponse<bool>> DeleteNewsAsync(Guid newsId)
        {
            try
            {
                var result = await _newsRepository.DeleteNewsAsync(newsId);
                return result 
                    ? ApiResponse<bool>.Success(true) 
                    : ApiResponse<bool>.Fail(404, $"Category with ID {newsId} not found.");
            }
            catch (Exception ex)
            {
                return ApiResponse<bool>.Fail(500, "An error occurred while deleting the category.");
            }
        }

        private PaginatedResponseDto<NewsResponseDto> PaginateNews(List<News> news, PaginationRequestDto pagination)
        {
            var totalItems = news.Count;
            var totalPages = (int)Math.Ceiling(totalItems / (double)pagination.PageSize);
            var currentPage = pagination.Page;

            var paginatedItems = news
                .Skip((currentPage - 1) * pagination.PageSize)
                .Take(pagination.PageSize)
                .Select(NewsMappingProfile.MapToResponseDto)
                .ToList();

            return new PaginatedResponseDto<NewsResponseDto>
            {
                Items = paginatedItems,
                TotalItems = totalItems,
                TotalPages = totalPages,
                CurrentPage = currentPage,
                HasNextPage = currentPage < totalPages,
                HasPreviousPage = currentPage > 1
            };
        }
        private PaginatedResponseDto<NewsResponseHomeDto> PaginateNewsHome(List<News> news, PaginationRequestDto pagination)
        {
            var totalItems = news.Count;
            var totalPages = (int)Math.Ceiling(totalItems / (double)pagination.PageSize);
            var currentPage = pagination.Page;

            var paginatedItems = news
                .Skip((currentPage - 1) * pagination.PageSize)
                .Take(pagination.PageSize)
                .Select(NewsMappingProfile.MapToResponseHomeDto)
                .ToList();

            return new PaginatedResponseDto<NewsResponseHomeDto>
            {
                Items = paginatedItems,
                TotalItems = totalItems,
                TotalPages = totalPages,
                CurrentPage = currentPage,
                HasNextPage = currentPage < totalPages,
                HasPreviousPage = currentPage > 1
            };
        }

        public async Task<ApiResponse<NewsReportResponseDto>> ReportNewsAsync(Guid newsId, ReportNewsDto reportDto, string reporterId)
        {
            try
            {
                Console.WriteLine($"[ReportNewsAsync] Start. newsId: {newsId}, reporterId: {reporterId}");
                Console.WriteLine($"[ReportNewsAsync] Report data: {JsonSerializer.Serialize(reportDto)}");

                var news = await _newsRepository.GetNewsByIdAsync(newsId);
                if (news == null)
                {
                    Console.WriteLine($"[ReportNewsAsync] News not found. newsId: {newsId}");
                    return ApiResponse<NewsReportResponseDto>.Fail(404, "News not found");
                }

                var report = new Report
                {
                    ReportId = Guid.NewGuid(),
                    TargetId = newsId.ToString(),
                    ReporterId = reporterId,
                    TargetType = ReportTargetType.News,
                    Reason = reportDto.Reason,
                    Status = ReportStatus.Pending,
                    CreatedAt = DateTime.UtcNow
                };

                Console.WriteLine($"[ReportNewsAsync] Creating report. ReportId: {report.ReportId}");
                var result = await _newsRepository.CreateNewsReportAsync(report);
                Console.WriteLine($"[ReportNewsAsync] Report created successfully");

                // Send notification to admin
                try
                {
                    Console.WriteLine($"[ReportNewsAsync] Sending notification to admin about new report");
                    var notificationResult = await _notificationService.SendAdminNewReportNotificationAsync(
                        reporterId,
                        "News",
                        newsId,
                        reportDto.Reason
                    );

                    if (!notificationResult.Flag)
                    {
                        Console.WriteLine($"[ReportNewsAsync] Failed to send notification to admin. Error: {notificationResult.Message}");
                        // Don't return error here as the report was created successfully
                    }
                    else
                    {
                        Console.WriteLine($"[ReportNewsAsync] Successfully sent notification to admin");
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[ReportNewsAsync] Error sending notification to admin: {ex}");
                    // Don't return error here as the report was created successfully
                }

                var response = _mapper.Map<NewsReportResponseDto>(result);
                return ApiResponse<NewsReportResponseDto>.Success(response);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ReportNewsAsync] Exception: {ex.Message}\n{ex.StackTrace}");
                return ApiResponse<NewsReportResponseDto>.Fail(500, "An error occurred while creating the report.");
            }
        }

        public async Task<ApiResponse<List<NewsReportResponseDto>>> GetNewsReportsByNewsIdAsync(string newsId)
        {
            try
            {
                var reports = await _newsRepository.GetNewsReportsByNewsIdAsync(newsId);
                return ApiResponse<List<NewsReportResponseDto>>.Success(reports.Select(MapToNewsReportResponseDto).ToList());
            }
            catch (Exception ex)
            {
                return ApiResponse<List<NewsReportResponseDto>>.Fail(500, "An error occurred while retrieving reports.");
            }
        }

        public async Task<ApiResponse<List<NewsReportResponseDto>>> GetNewsReportsByReporterIdAsync(string reporterId)
        {
            try
            {
                var reports = await _newsRepository.GetNewsReportsByReporterIdAsync(reporterId);
                return ApiResponse<List<NewsReportResponseDto>>.Success(reports.Select(MapToNewsReportResponseDto).ToList());
            }
            catch (Exception ex)
            {
                return ApiResponse<List<NewsReportResponseDto>>.Fail(500, "An error occurred while retrieving reports.");
            }
        }

        public async Task<ApiResponse<List<NewsReportResponseDto>>> GetAllNewsReportsAsync()
        {
            try
            {
                var reports = await _newsRepository.GetAllNewsReportsAsync();
                return ApiResponse<List<NewsReportResponseDto>>.Success(reports.Select(MapToNewsReportResponseDto).ToList());
            }
            catch (Exception ex)
            {
                return ApiResponse<List<NewsReportResponseDto>>.Fail(500, "An error occurred while retrieving reports.");
            }
        }

        public async Task<ApiResponse<NewsReportResponseDto>> UpdateNewsReportStatusAsync(Guid reportId, ReportStatus status)
        {
            try
            {
                var report = await _newsRepository.UpdateNewsReportStatusAsync(reportId, status);
                return ApiResponse<NewsReportResponseDto>.Success(MapToNewsReportResponseDto(report));
            }
            catch (Exception ex)
            {
                return ApiResponse<NewsReportResponseDto>.Fail(500, "An error occurred while updating report status.");
            }
        }

        private NewsReportResponseDto MapToNewsReportResponseDto(Report report)
        {
            return new NewsReportResponseDto
            {
                ReportId = report.ReportId,
                NewsId = report.TargetId,
                ReporterId = report.ReporterId,
                Reason = report.Reason,
                Description = report.Description,
                Status = report.Status,
                CreatedAt = report.GetCreatedAtInVietnamTime(),
                UpdatedAt = report.GetUpdatedAtInVietnamTime()
            };
        }

        public async Task<ApiResponse<PaginatedResponseDto<NewsResponseDto>>> GetNewsFromFollowedEventManagersAsync(PaginationRequestDto pagination, string userId)
        {
            try
            {
                var news = await _newsRepository.GetNewsFromFollowedEventManagersAsync(userId);
                var paginatedNews = PaginateNews(news, pagination);
                return ApiResponse<PaginatedResponseDto<NewsResponseDto>>.Success(paginatedNews);
            }
            catch (Exception ex)
            {
                return ApiResponse<PaginatedResponseDto<NewsResponseDto>>.Fail(500, "An error occurred while retrieving news from followed event managers.");
            }
        }
    }
} 