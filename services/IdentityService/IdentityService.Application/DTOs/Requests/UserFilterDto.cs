using System.ComponentModel.DataAnnotations;

namespace IdentityService.Application.DTOs.Requests
{
    public class UserFilterDto
    {
        // Search term - tìm kiếm trong tất cả trường
        public string? SearchTerm { get; set; }

        // Role filter
        public string? Role { get; set; }

        // Status filters
        public bool? IsActive { get; set; }
        public bool? IsOnline { get; set; }
        public bool? IsEmailVerified { get; set; }

        // Gender filter
        public string? Gender { get; set; }

        // Location filter
        public string? Location { get; set; }

        // Date range filters
        public DateTime? CreatedFrom { get; set; }
        public DateTime? CreatedTo { get; set; }
        public DateTime? LastLoginFrom { get; set; }
        public DateTime? LastLoginTo { get; set; }

        // Sorting
        public string? SortBy { get; set; }
        public bool SortDescending { get; set; } = true;
    }
} 