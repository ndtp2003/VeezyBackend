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
using Data.Mongo;
using MongoDB.Driver;

namespace EventService.Infrastructure.Services
{
    public class NewsService : INewsService
    {
        private readonly INewsRepository _newsRepository;
        private readonly IEventRepository _eventRepository;
        private readonly INotificationService _notificationService;
        private readonly IMapper _mapper;
        private readonly MongoDbContext _mongoDbContext;

        public NewsService(INewsRepository newsRepository, IEventRepository eventRepository, INotificationService notificationService, IMapper mapper, MongoDbContext mongoDbContext)
        {
            _newsRepository = newsRepository;
            _eventRepository = eventRepository;
            _notificationService = notificationService;
            _mapper = mapper;
            _mongoDbContext = mongoDbContext;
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

                // Kiểm tra userId tồn tại
                var userExists = await _eventRepository.CheckUserExist(newsDto.AuthorId);
                if (!userExists)
                {
                    Console.WriteLine($"[CreateNewsAsync] User not found. UserId: {newsDto.AuthorId}");
                    return ApiResponse<NewsResponseDto>.Fail(404, $"User with ID {newsDto.AuthorId} not found.");
                }
                Console.WriteLine($"[CreateNewsAsync] User found. UserId: {newsDto.AuthorId}");

                var news = new News
                {
                    NewsId = Guid.NewGuid(),
                    AuthorId = newsDto.AuthorId, // userId
                    EventId = newsDto.EventId,
                    NewsTitle = newsDto.NewsTitle,
                    NewsDescription = newsDto.NewsDescription,
                    NewsContent = newsDto.NewsContent,
                    IsApprove = newsDto.IsApprove, // Use from DTO
                    Status = newsDto.Status, // Use from DTO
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
                try
                {
                    if (!string.IsNullOrEmpty(newsDto.AuthorId))
                    {
                        Console.WriteLine($"[CreateNewsAsync] Starting notification process. AuthorId: {newsDto.AuthorId}");
                        
                        // Tìm User từ UserId để lấy AccountId
                        var user = await _mongoDbContext.Users.Find(u => u.UserId.ToString() == newsDto.AuthorId).FirstOrDefaultAsync();
                        Console.WriteLine($"[CreateNewsAsync] User found: {user != null}, AccountId: {user?.AccountId}");
                        
                        if (user != null && !string.IsNullOrEmpty(user.AccountId))
                        {
                            Guid eventManagerAccountId;
                            if (Guid.TryParse(user.AccountId, out eventManagerAccountId))
                            {
                                Console.WriteLine($"[CreateNewsAsync] Sending notification to followers. EventManagerAccountId: {eventManagerAccountId}");
                                
                                // Gửi notification cho followers
                                var followerResult = await _notificationService.SendEventManagerNewPostNotificationAsync(
                                    eventManagerAccountId,
                                    news.NewsTitle,
                                    news.NewsId
                                );
                                Console.WriteLine($"[CreateNewsAsync] Follower notification result: {followerResult.Flag}, Message: {followerResult.Message}");
                                
                                // Gửi thông báo cho admin nếu là event manager tạo
                                var adminResult = await _notificationService.SendAdminNewPostNotificationAsync(
                                    news.NewsTitle,
                                    news.NewsId,
                                    user.AccountId
                                );
                                Console.WriteLine($"[CreateNewsAsync] Admin notification result: {adminResult.Flag}, Message: {adminResult.Message}");
                                
                                Console.WriteLine($"[CreateNewsAsync] All notifications sent successfully.");
                            }
                            else
                            {
                                Console.WriteLine($"[CreateNewsAsync] User.AccountId is not a valid Guid: {user.AccountId}");
                            }
                        }
                        else
                        {
                            Console.WriteLine($"[CreateNewsAsync] User not found or AccountId is null. UserId: {newsDto.AuthorId}");
                        }
                    }
                    else
                    {
                        Console.WriteLine($"[CreateNewsAsync] AuthorId is null or empty, skipping notifications.");
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[CreateNewsAsync] Error sending notifications: {ex.Message}\n{ex.StackTrace}");
                    // Không throw exception vì news đã được tạo thành công
                }

                Console.WriteLine($"[CreateNewsAsync] Success. NewsId: {news.NewsId}");
                
                // Lấy authorName để trả về trong response
                string authorName = await _eventRepository.GetUserNameByIdAsync(result.AuthorId);
                return ApiResponse<NewsResponseDto>.Success(NewsMappingProfile.MapToResponseMobileDto(result, authorName));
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
                string authorName = await _eventRepository.GetUserNameByIdAsync(news.AuthorId);
                return ApiResponse<NewsResponseDto>.Success(NewsMappingProfile.MapToResponseMobileDto(news, authorName));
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
                var paginatedNews = await PaginateNewsAsync(news, pagination);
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
                var news = await _newsRepository.GetNewsByIsApproveAsync(NewsStatus.Approved);
                var paginatedNews = await PaginateNewsAsync(news, pagination);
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
                var paginatedNews = await PaginateNewsAsync(news, pagination);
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
                news = news.Where(n => n.IsApprove == NewsStatus.Approved && n.Status == true).ToList();
                var paginatedNews = await PaginateNewsAsync(news, pagination);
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
                //var news = await _newsRepository.GetNewsByIsApproveAsync(NewsStatus.Approved);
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
                var news = await _newsRepository.GetNewsByIdAsync(newsId);
                if (news == null)
                    return ApiResponse<NewsResponseDto>.Fail(404, $"News with ID {newsId} not found.");

                // Luôn cập nhật AuthorId bằng userId đã được lấy từ token ở controller
                news.AuthorId = newsDto.AuthorId;
                news.NewsTitle = newsDto.NewsTitle;
                news.NewsDescription = newsDto.NewsDescription;
                news.NewsContent = newsDto.NewsContent;
                news.ImageUrl = newsDto.ImageUrl;
                news.UpdatedAt = DateTime.UtcNow;

                await _newsRepository.UpdateNewsAsync(news);
                return ApiResponse<NewsResponseDto>.Success(NewsMappingProfile.MapToResponseDto(news));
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

        private async Task<PaginatedResponseDto<NewsResponseDto>> PaginateNewsAsync(List<News> news, PaginationRequestDto pagination)
        {
            var totalItems = news.Count;
            var totalPages = (int)Math.Ceiling(totalItems / (double)pagination.PageSize);
            var currentPage = pagination.Page;

            var paginatedNews = news
                .Skip((currentPage - 1) * pagination.PageSize)
                .Take(pagination.PageSize)
                .ToList();

            var paginatedItems = new List<NewsResponseDto>();
            foreach (var newsItem in paginatedNews)
            {
                string authorName = await _eventRepository.GetUserNameByIdAsync(newsItem.AuthorId);
                paginatedItems.Add(NewsMappingProfile.MapToResponseMobileDto(newsItem, authorName));
            }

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
                    TargetType = Data.Mongo.Entities.ReportTargetType.News,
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
                var paginatedNews = await PaginateNewsAsync(news, pagination);
                return ApiResponse<PaginatedResponseDto<NewsResponseDto>>.Success(paginatedNews);
            }
            catch (Exception ex)
            {
                return ApiResponse<PaginatedResponseDto<NewsResponseDto>>.Fail(500, "An error occurred while retrieving news from followed event managers.");
            }
        }

        public async Task<ApiResponse<NewsResponseDto>> ApproveNewsAsync(Guid newsId)
        {
            try
            {
                var news = await _newsRepository.GetNewsByIdAsync(newsId);
                if (news == null)
                    return ApiResponse<NewsResponseDto>.Fail(404, $"News with ID {newsId} not found.");
                if (news.IsApprove == NewsStatus.Approved)
                    return ApiResponse<NewsResponseDto>.Fail(400, "News is already approved.");

                news.IsApprove = NewsStatus.Approved;
                news.UpdatedAt = DateTime.UtcNow;
                await _newsRepository.UpdateNewsAsync(news);

                // Gửi notification cho author nếu không phải admin tạo
                // Tìm User từ UserId để lấy AccountId
                var user = await _mongoDbContext.Users.Find(u => u.UserId.ToString() == news.AuthorId).FirstOrDefaultAsync();
                if (user != null && !string.IsNullOrEmpty(user.AccountId))
                {
                    var account = await _mongoDbContext.Accounts.Find(a => a.AccountId == Guid.Parse(user.AccountId)).FirstOrDefaultAsync();
                    if (account == null || account.Role != SharedPref.Enums.Role.Admin)
                    {
                        await _notificationService.SendNewsApprovedNotificationAsync(user.AccountId, news.NewsTitle, news.NewsId);
                    }
                }
                return ApiResponse<NewsResponseDto>.Success(NewsMappingProfile.MapToResponseDto(news));
            }
            catch (Exception ex)
            {
                return ApiResponse<NewsResponseDto>.Fail(500, "An error occurred while approving the news.");
            }
        }

        public async Task<ApiResponse<NewsResponseDto>> RejectNewsAsync(Guid newsId, string rejectionReason)
        {
            try
            {
                var news = await _newsRepository.GetNewsByIdAsync(newsId);
                if (news == null)
                    return ApiResponse<NewsResponseDto>.Fail(404, $"News with ID {newsId} not found.");
                if (news.IsApprove == NewsStatus.Rejected)
                    return ApiResponse<NewsResponseDto>.Fail(400, "News is already rejected.");

                news.IsApprove = NewsStatus.Rejected;
                news.RejectionReason = rejectionReason;
                news.UpdatedAt = DateTime.UtcNow;
                await _newsRepository.UpdateNewsAsync(news);

                // Gửi notification cho author nếu không phải admin tạo
                // Tìm User từ UserId để lấy AccountId
                var user = await _mongoDbContext.Users.Find(u => u.UserId.ToString() == news.AuthorId).FirstOrDefaultAsync();
                if (user != null && !string.IsNullOrEmpty(user.AccountId))
                {
                    var account = await _mongoDbContext.Accounts.Find(a => a.AccountId == Guid.Parse(user.AccountId)).FirstOrDefaultAsync();
                    if (account == null || account.Role != SharedPref.Enums.Role.Admin)
                    {
                        await _notificationService.SendNewsRejectedNotificationAsync(user.AccountId, news.NewsTitle, news.NewsId, rejectionReason);
                    }
                }
                return ApiResponse<NewsResponseDto>.Success(NewsMappingProfile.MapToResponseDto(news));
            }
            catch (Exception ex)
            {
                return ApiResponse<NewsResponseDto>.Fail(500, "An error occurred while rejecting the news.");
            }
        }

        public async Task<ApiResponse<PaginatedResponseDto<NewsResponseDto>>> GetPendingNewsAsync(PaginationRequestDto pagination)
        {
            try
            {
                var news = await _newsRepository.GetNewsByIsApproveAsync(NewsStatus.Pending);
                var paginatedNews = await PaginateNewsAsync(news, pagination);
                return ApiResponse<PaginatedResponseDto<NewsResponseDto>>.Success(paginatedNews);
            }
            catch (Exception ex)
            {
                return ApiResponse<PaginatedResponseDto<NewsResponseDto>>.Fail(500, "An error occurred while retrieving pending news.");
            }
        }

        public async Task<ApiResponse<PaginatedResponseDto<NewsResponseDto>>> GetRejectedNewsAsync(PaginationRequestDto pagination)
        {
            try
            {
                var news = await _newsRepository.GetNewsByIsApproveAsync(NewsStatus.Rejected);
                var paginatedNews = await PaginateNewsAsync(news, pagination);
                return ApiResponse<PaginatedResponseDto<NewsResponseDto>>.Success(paginatedNews);
            }
            catch (Exception ex)
            {
                return ApiResponse<PaginatedResponseDto<NewsResponseDto>>.Fail(500, "An error occurred while retrieving rejected news.");
            }
        }

        public async Task<ApiResponse<PaginatedResponseDto<NewsResponseDto>>> GetMyNewsAsync(PaginationRequestDto pagination, string authorId)
        {
            try
            {
                // authorId bây giờ đã là UserId được truyền từ controller
                Console.WriteLine($"[GetMyNewsAsync] Start. Received UserId: {authorId}, Page: {pagination.Page}, PageSize: {pagination.PageSize}");

                // Step 1: Get news by UserId (assuming News.AuthorId stores UserId)
                var news = await _newsRepository.GetNewsByAuthorAsync(authorId);
                Console.WriteLine($"[GetMyNewsAsync] Found {news.Count} news items for UserId: {authorId}");
                
                var paginatedNews = await PaginateNewsAsync(news, pagination);
                Console.WriteLine($"[GetMyNewsAsync] After pagination: {paginatedNews.Items.Count} items, TotalPages: {paginatedNews.TotalPages}");
                
                return ApiResponse<PaginatedResponseDto<NewsResponseDto>>.Success(paginatedNews);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[GetMyNewsAsync] Exception: {ex.Message}\n{ex.StackTrace}");
                return ApiResponse<PaginatedResponseDto<NewsResponseDto>>.Fail(500, "An error occurred while retrieving your news.");
            }
        }

        public async Task<User?> GetUserByAccountId(string accountId)
        {
            return await _mongoDbContext.Users.Find(u => u.AccountId == accountId).FirstOrDefaultAsync();
        }

        // Migration method to update existing news from Status to IsApprove
        public async Task<ApiResponse<bool>> MigrateNewsStatusToIsApproveAsync()
        {
            try
            {
                var allNews = await _newsRepository.GetAllNewsAsync();
                var updatedCount = 0;

                foreach (var news in allNews)
                {
                    // Check if the news still has the old Status field (this would be a dynamic check)
                    // For now, we'll assume all existing news need to be updated
                    // In a real scenario, you might want to check if the field exists
                    
                    // Set IsApprove based on the current logic:
                    // - If news was previously approved, set IsApprove = true
                    // - If news was pending or rejected, set IsApprove = false
                    
                    // For now, we'll set all existing news to pending (IsApprove = false)
                    // You can modify this logic based on your requirements
                    news.IsApprove = NewsStatus.Pending;
                    news.Status = true; // Set to visible by default
                    news.UpdatedAt = DateTime.UtcNow;
                    
                    await _newsRepository.UpdateNewsAsync(news);
                    updatedCount++;
                }

                return ApiResponse<bool>.Success(true);
            }
            catch (Exception ex)
            {
                return ApiResponse<bool>.Fail(500, $"Error during migration: {ex.Message}");
            }
        }

        public async Task<ApiResponse<NewsResponseDto>> UpdateNewsStatusAsync(Guid newsId, bool status)
        {
            try
            {
                var news = await _newsRepository.GetNewsByIdAsync(newsId);
                if (news == null)
                    return ApiResponse<NewsResponseDto>.Fail(404, $"News with ID {newsId} not found.");

                news.Status = status;
                news.UpdatedAt = DateTime.UtcNow;
                await _newsRepository.UpdateNewsAsync(news);

                return ApiResponse<NewsResponseDto>.Success(NewsMappingProfile.MapToResponseDto(news));
            }
            catch (Exception ex)
            {
                return ApiResponse<NewsResponseDto>.Fail(500, "An error occurred while updating the news status.");
            }
        }

        public async Task DeleteReportsByTargetIdAndTypeAsync(string targetId, Data.Mongo.Entities.ReportTargetType targetType)
        {
            try
            {
                Console.WriteLine($"[DeleteReportsByTargetIdAndTypeAsync] Start. TargetId: {targetId}, TargetType: {targetType}");
                
                // Gọi hàm từ NewsRepository
                await _newsRepository.DeleteReportsByTargetIdAndTypeAsync(targetId, targetType);
                
                Console.WriteLine($"[DeleteReportsByTargetIdAndTypeAsync] Completed successfully");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[DeleteReportsByTargetIdAndTypeAsync] Error: {ex.Message}");
                throw;
            }
        }

        public async Task<long> DeleteNewsByEventIdAsync(string eventId)
        {
            return await _newsRepository.DeleteNewsByEventIdAsync(eventId);
        }
    }
} 