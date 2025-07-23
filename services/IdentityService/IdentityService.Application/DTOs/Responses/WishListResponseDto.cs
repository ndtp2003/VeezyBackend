using System;
using SharedPref.Enums;

namespace IdentityService.Application.DTOs.Responses;

public class WishListResponseDto
{
    public Guid WishListId { get; set; }
    public Guid UserId { get; set; }
    public string? UserName { get; set; }
    public Guid EventId { get; set; }
    public string? EventName { get; set; }
    public DateTime CreatedAt { get; set; }
} 