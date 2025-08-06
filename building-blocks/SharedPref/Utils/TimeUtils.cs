using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SharedPref.Utils
{
    public static class TimeUtils
    {
        private static readonly TimeZoneInfo VietnamTimeZone = GetVietnamTimeZone();
        
        private static TimeZoneInfo GetVietnamTimeZone()
        {
            try
            {
                // Try Windows timezone first
                return TimeZoneInfo.FindSystemTimeZoneById("SE Asia Standard Time");
            }
            catch (TimeZoneNotFoundException)
            {
                try
                {
                    // Try Linux/Unix timezone
                    return TimeZoneInfo.FindSystemTimeZoneById("Asia/Ho_Chi_Minh");
                }
                catch (TimeZoneNotFoundException)
                {
                    // Fallback: Create custom UTC+7 timezone
                    return TimeZoneInfo.CreateCustomTimeZone(
                        "Vietnam Standard Time",
                        TimeSpan.FromHours(7),
                        "Vietnam Standard Time",
                        "Vietnam Standard Time"
                    );
                }
            }
        }

        public static DateTime ConvertToUtc(DateTime vietnamTime)
        {
            if (vietnamTime.Kind == DateTimeKind.Utc)
                return vietnamTime;

            return TimeZoneInfo.ConvertTimeToUtc(
                DateTime.SpecifyKind(vietnamTime, DateTimeKind.Unspecified), 
                VietnamTimeZone);
        }

        public static DateTime ConvertToVietnamTime(DateTime utcTime)
        {
            if (utcTime.Kind != DateTimeKind.Utc)
                utcTime = DateTime.SpecifyKind(utcTime, DateTimeKind.Utc);

            return TimeZoneInfo.ConvertTimeFromUtc(utcTime, VietnamTimeZone);
        }

        // Nếu cần, bạn cũng có thể thêm phương thức chuyển đổi ngược từ giờ Việt Nam về UTC
        public static DateTime ConvertToUtcTime(DateTime vietnamTime)
        {
            DateTime utcTime = TimeZoneInfo.ConvertTimeToUtc(vietnamTime, VietnamTimeZone);
            return utcTime;
        }
    }
}

