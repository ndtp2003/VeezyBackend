using Data.Mongo.Entities;
using SharedPref.Enums;

namespace NotificationService.Application.DTOs.Responses
{
    public class NotificationResponseDto
    {
        public Guid NotificationId { get; set; }
        public string UserId { get; set; } = null!;
        public string NotificationTitle { get; set; } = null!;
        public string NotificationMessage { get; set; } = null!;
        public NotificationType NotificationType { get; set; }
        public bool IsRead { get; set; }
        public string? RedirectUrl { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime CreatedAtVietnam { get; set; }
        public DateTime? ReadAt { get; set; }
        public DateTime? ReadAtVietnam { get; set; }
        public string? Username { get; set; }

        public static NotificationResponseDto FromEntity(Notification notification)
        {
            return new NotificationResponseDto
            {
                NotificationId = notification.NotificationId,
                UserId = notification.UserId,
                NotificationTitle = notification.NotificationTitle,
                NotificationMessage = notification.NotificationMessage,
                NotificationType = notification.NotificationType,
                IsRead = notification.IsRead,
                RedirectUrl = notification.RedirectUrl,
                CreatedAt = notification.CreatedAt,
                CreatedAtVietnam = notification.GetCreatedAtInVietnamTime(),
                ReadAt = notification.ReadAt,
                ReadAtVietnam = notification.GetReadAtInVietnamTime(),
                Username = notification.Username
            };
        }
    }
} 