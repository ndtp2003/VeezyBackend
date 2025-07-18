using Data.Mongo.Entities;
using SharedPref.Enums;

namespace NotificationService.Application.DTOs.Responses
{
    public class AdminNotificationResponseDto
    {
        public Guid NotificationId { get; set; }
        public string Title { get; set; } = null!;
        public string Message { get; set; } = null!;
        public AdminNotificationType Type { get; set; }
        public AdminNotificationTargetType TargetType { get; set; }
        public string? TargetId { get; set; }
        public string? SenderId { get; set; }
        public string? Username { get; set; }
        public bool IsRead { get; set; }
        public DateTime? ReadAt { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }
} 