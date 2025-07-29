using System;

namespace IdentityService.Application.DTOs.Requests
{
    public class UserAccountFilterDto
    {
        public string? SearchTerm { get; set; }
        public string? Role { get; set; }
        public bool? IsActive { get; set; }
        public bool? IsOnline { get; set; }
        public bool? IsEmailVerified { get; set; }
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 10;
        public string? SortBy { get; set; }
        public bool SortDescending { get; set; } = true;
    }
} 