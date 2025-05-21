using System.ComponentModel.DataAnnotations;

namespace TicketService.Application.DTOs.Requests
{
    public class UpdateTicketStatusRequest
    {
        [Required]
        public bool Status { get; set; }
    }
} 