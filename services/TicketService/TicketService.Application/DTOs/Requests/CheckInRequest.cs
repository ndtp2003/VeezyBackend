using System.ComponentModel.DataAnnotations;

namespace TicketService.Application.DTOs.Requests;

public class CheckInRequest
{
    [Required]
    public string QrCode { get; set; } = null!;

    [Required]
    public string CheckedInBy { get; set; } = null!;

    public string? FaceImageUrl { get; set; }

    public string? Notes { get; set; }
} 