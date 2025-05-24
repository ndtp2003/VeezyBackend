using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using SharedPref.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TicketService.Application.DTOs.Responses
{
    public class PaymentFinalResponse
    {
        public Guid? PaymentId { get; set; }
        public string? OrderId { get; set; } = null!;
        public string? Amount { get; set; }
        public PaymentMethod? PaymentMethod { get; set; }
        public PaymentStatus? PaymentStatus { get; set; }
        public string? TransactionCode { get; set; } = null!;
        public DateTime? PaidAt { get; set; }
    }
}
