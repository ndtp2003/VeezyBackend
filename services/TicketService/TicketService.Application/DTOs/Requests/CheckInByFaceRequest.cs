using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace TicketService.Application.DTOs.Requests;

public class CheckInByFaceRequest
{
    [Required]
    public string EventId { get; set; } = null!;

    [Required]
    public IFormFile FaceImage { get; set; } = null!;
} 