using Data.Mongo;
using Data.Mongo.Entities;
using MongoDB.Driver;
using NotificationService.Application.Common;
using NotificationService.Application.DTOs.Responses;
using NotificationService.Application.Interfaces;

namespace NotificationService.Infrastructure.Services
{
    public class NotificationServiceImpl : INotificationService
    {
        private readonly MongoDbContext _mongoDbContext;

        public NotificationServiceImpl(MongoDbContext mongoDbContext)
        {
            _mongoDbContext = mongoDbContext;
        }

        public async Task<ApiResponse<PaginatedResponseDto<NotificationResponseDto>>> GetUserNotificationsAsync(string userId, int page, int pageSize)
        {
            try
            {
                var filter = Builders<Notification>.Filter.Eq(n => n.UserId, userId);
                var totalItems = await _mongoDbContext.Notifications.CountDocumentsAsync(filter);
                var totalPages = (int)Math.Ceiling(totalItems / (double)pageSize);
                var skip = (page - 1) * pageSize;

                var notifications = await _mongoDbContext.Notifications
                    .Find(filter)
                    .Sort(Builders<Notification>.Sort.Descending(n => n.CreatedAt))
                    .Skip(skip)
                    .Limit(pageSize)
                    .ToListAsync();

                var notificationDtos = notifications.Select(NotificationResponseDto.FromEntity).ToList();

                var paginatedResponse = new PaginatedResponseDto<NotificationResponseDto>
                {
                    Items = notificationDtos,
                    TotalItems = (int)totalItems,
                    TotalPages = totalPages,
                    CurrentPage = page,
                    HasNextPage = page < totalPages,
                    HasPreviousPage = page > 1
                };

                return ApiResponse<PaginatedResponseDto<NotificationResponseDto>>.Success(paginatedResponse);
            }
            catch (Exception ex)
            {
                return ApiResponse<PaginatedResponseDto<NotificationResponseDto>>.Fail(500, "An error occurred while retrieving notifications.");
            }
        }

        public async Task<ApiResponse<PaginatedResponseDto<NotificationResponseDto>>> GetAllNotificationsAsync(int page, int pageSize)
        {
            try
            {
                var totalItems = await _mongoDbContext.Notifications.CountDocumentsAsync(Builders<Notification>.Filter.Empty);
                var totalPages = (int)Math.Ceiling(totalItems / (double)pageSize);
                var skip = (page - 1) * pageSize;

                var notifications = await _mongoDbContext.Notifications
                    .Find(Builders<Notification>.Filter.Empty)
                    .Sort(Builders<Notification>.Sort.Descending(n => n.CreatedAt))
                    .Skip(skip)
                    .Limit(pageSize)
                    .ToListAsync();

                var notificationDtos = notifications.Select(NotificationResponseDto.FromEntity).ToList();

                var paginatedResponse = new PaginatedResponseDto<NotificationResponseDto>
                {
                    Items = notificationDtos,
                    TotalItems = (int)totalItems,
                    TotalPages = totalPages,
                    CurrentPage = page,
                    HasNextPage = page < totalPages,
                    HasPreviousPage = page > 1
                };

                return ApiResponse<PaginatedResponseDto<NotificationResponseDto>>.Success(paginatedResponse);
            }
            catch (Exception ex)
            {
                return ApiResponse<PaginatedResponseDto<NotificationResponseDto>>.Fail(500, "An error occurred while retrieving notifications.");
            }
        }
    }
} 