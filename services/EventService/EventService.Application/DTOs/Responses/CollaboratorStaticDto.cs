using System;

namespace EventService.Application.DTOs.Responses
{
    public class CollaboratorStaticDto
    {
        public int TotalEvents { get; set; }
        public int OngoingEvents { get; set; }
        public int UpcomingEvents { get; set; }
        public int CompletedEvents { get; set; }
        public int TotalCheckIns { get; set; }
        public DateTime GeneratedAt { get; set; } = DateTime.UtcNow;
    }
} 