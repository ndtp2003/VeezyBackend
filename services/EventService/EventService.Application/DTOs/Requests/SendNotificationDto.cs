using System.ComponentModel.DataAnnotations;

namespace EventService.Application.DTOs.Requests;

public class SendNotificationDto
{
    [Required]
    [StringLength(200)]
    public string Subject { get; set; } = null!;

    [Required]
    [StringLength(5000)]
    public string Content { get; set; } = null!;

    [Required]
    public string RecipientType { get; set; } = "all"; // all, customers, managers, collaborators
} 