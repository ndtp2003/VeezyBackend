namespace IdentityService.Application.Common
{
    public class AuthSessionDto
    {
        public string DeviceInfo { get; set; } = null!;
        public string IpAddress { get; set; } = null!;
        public string Location { get; set; } = null!;
        public DateTime LastUsedAt { get; set; }
        public DateTime ExpiresAt { get; set; }
    }
} 