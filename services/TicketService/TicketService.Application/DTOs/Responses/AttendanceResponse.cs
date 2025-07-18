using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Bson;
using SharedPref.Enums;
using SharedPref.Utils;

namespace TicketService.Application.DTOs.Responses
{
    public class AttendanceResponse
    {
        public Guid AttendanceId { get; set; }
        public string EventId { get; set; } = null!;
        public string EventName { get; set; } = null!;
        public string AccountId { get; set; } = null!;
        public string UserId { get; set; } = null!;
        public string FullName { get; set; } = null!;
        public Role Role { get; set; }
        public DateTime? JoinedAt { get; set; }
        public DateTime? CheckedInAt { get; set; }
    }
}
