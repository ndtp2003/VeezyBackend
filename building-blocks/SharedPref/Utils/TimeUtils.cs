using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SharedPref.Utils
{
    public static class TimeUtils
    {
        public static DateTime ConvertToVietnamTime(DateTime utcTime)
        {
            TimeZoneInfo vietnamTimeZone = TimeZoneInfo.FindSystemTimeZoneById("SE Asia Standard Time");
            DateTime vietnamTime = TimeZoneInfo.ConvertTimeFromUtc(utcTime, vietnamTimeZone);
            return vietnamTime;
        }

        // Nếu cần, bạn cũng có thể thêm phương thức chuyển đổi ngược từ giờ Việt Nam về UTC
        public static DateTime ConvertToUtcTime(DateTime vietnamTime)
        {
            TimeZoneInfo vietnamTimeZone = TimeZoneInfo.FindSystemTimeZoneById("SE Asia Standard Time");
            DateTime utcTime = TimeZoneInfo.ConvertTimeToUtc(vietnamTime, vietnamTimeZone);
            return utcTime;
        }
    }
}

