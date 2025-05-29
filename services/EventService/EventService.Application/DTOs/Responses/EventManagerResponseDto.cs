using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Bson;
using SharedPref.Enums;

namespace EventService.Application.DTOs.Responses
{
    public class EventManagerResponseDto
    {
        public Guid EMId { get; set; }
        public string EventId { get; set; } = null!;
        public string AccountId { get; set; } = null!;
        public string FullName { get; set; } = null!;
        public Role Role { get; set; }
        public Permisson Permisson { get; set; }
        public string AddedBy { get; set; } = null!;
        public DateTime AddedAt { get; set; }
    }
}
