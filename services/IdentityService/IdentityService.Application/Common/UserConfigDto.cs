using SharedPref.Enums;

namespace IdentityService.Application.Common
{
    public class UserConfigDto
    {
        public Language Language { get; set; }
        public Theme Theme { get; set; }
        public bool ReceiveEmail { get; set; }
        public bool ReceiveNotify { get; set; }
    }
} 