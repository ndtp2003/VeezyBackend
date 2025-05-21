using System.ComponentModel.DataAnnotations;
using SharedPref.Enums;

namespace TicketService.Application.DTOs.Requests;

public class UpdateOrderStatusRequest
{
    [Required]
    public TicketOrderStatus Status { get; set; }
} 