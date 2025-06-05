using System;
using SharedPref.Enums;

namespace IdentityService.Application.DTOs.Responses;

public class FollowResponseDto
{
    public Guid FollowId { get; set; }
    public Guid FollowerId { get; set; }
    public string FollowerUsername { get; set; } = null!;
    public string FollowerFullName { get; set; } = null!;
    public string? FollowerAvatar { get; set; }
    public Guid FollowingId { get; set; }
    public string FollowingUsername { get; set; } = null!;
    public string FollowingFullName { get; set; } = null!;
    public string? FollowingAvatar { get; set; }
    public Role FollowingRole { get; set; }
    public DateTime CreatedAt { get; set; }
    public bool IsActive { get; set; }
} 