using SharedPref.Enums;

namespace SharedPref.Utils
{
    public static class DateRangeUtils
    {
        public static (DateTime StartDate, DateTime EndDate) GetDateRange(TimePeriod period, DateTime? customStart = null, DateTime? customEnd = null)
        {
            var now = DateTime.UtcNow;
            var today = now.Date;
            var minTime = new DateTime(2020, 01, 01, 0, 0, 0);

            switch (period)
            {
                case TimePeriod.Today:
                    return (today, today.AddDays(1).AddSeconds(-1));
                    
                case TimePeriod.Yesterday:
                    return (today.AddDays(-1), today.AddSeconds(-1));
                    
                case TimePeriod.ThisWeek:
                    var startOfWeek = today.AddDays(-(int)today.DayOfWeek);
                    return (startOfWeek, now);
                    
                case TimePeriod.LastWeek:
                    var lastWeekStart = today.AddDays(-7 - (int)today.DayOfWeek);
                    var lastWeekEnd = lastWeekStart.AddDays(7).AddSeconds(-1);
                    return (lastWeekStart, lastWeekEnd);
                    
                case TimePeriod.ThisMonth:
                    var startOfMonth = new DateTime(today.Year, today.Month, 1);
                    return (startOfMonth, now);
                    
                case TimePeriod.LastMonth:
                    var lastMonthStart = new DateTime(today.Year, today.Month, 1).AddMonths(-1);
                    var lastMonthEnd = new DateTime(today.Year, today.Month, 1).AddSeconds(-1);
                    return (lastMonthStart, lastMonthEnd);
                    
                case TimePeriod.ThisQuarter:
                    var quarter = (today.Month - 1) / 3;
                    var startOfQuarter = new DateTime(today.Year, quarter * 3 + 1, 1);
                    return (startOfQuarter, now);
                    
                case TimePeriod.LastQuarter:
                    var currentQuarter = (today.Month - 1) / 3;
                    var lastQuarterStart = new DateTime(today.Year, currentQuarter * 3 + 1, 1).AddMonths(-3);
                    var lastQuarterEnd = new DateTime(today.Year, currentQuarter * 3 + 1, 1).AddSeconds(-1);
                    return (lastQuarterStart, lastQuarterEnd);
                    
                case TimePeriod.ThisYear:
                    var startOfYear = new DateTime(today.Year, 1, 1);
                    return (startOfYear, now);
                    
                case TimePeriod.LastYear:
                    var lastYearStart = new DateTime(today.Year - 1, 1, 1);
                    var lastYearEnd = new DateTime(today.Year, 1, 1).AddSeconds(-1);
                    return (lastYearStart, lastYearEnd);
                    
                case TimePeriod.Last7Days:
                    return (today.AddDays(-7), now);
                    
                case TimePeriod.Last30Days:
                    return (today.AddDays(-30), now);
                    
                case TimePeriod.Last90Days:
                    return (today.AddDays(-90), now);
                    
                case TimePeriod.Last365Days:
                    return (today.AddDays(-365), now);
                    
                case TimePeriod.AllTime:
                    return (minTime, now);
                    
                case TimePeriod.Custom:
                    if (!customStart.HasValue || !customEnd.HasValue)
                        throw new ArgumentException("Custom period requires both start and end dates");
                    return (customStart.Value, customEnd.Value);
                    
                default:
                    return (today, now);
            }
        }
        
        public static List<DateTime> GetDatePoints(TimePeriod period, int numberOfPoints = 7)
        {
            var (startDate, endDate) = GetDateRange(period);
            var points = new List<DateTime>();
            
            if (period == TimePeriod.Today || period == TimePeriod.Yesterday)
            {
                // Hourly points for daily view
                var totalHours = (int)(endDate - startDate).TotalHours;
                var interval = Math.Max(1, totalHours / numberOfPoints);
                
                for (int i = 0; i <= numberOfPoints; i++)
                {
                    points.Add(startDate.AddHours(i * interval));
                }
            }
            else if (period == TimePeriod.ThisWeek || period == TimePeriod.LastWeek || 
                     period == TimePeriod.Last7Days)
            {
                // Daily points for weekly view
                for (int i = 0; i < 7; i++)
                {
                    points.Add(startDate.AddDays(i));
                }
            }
            else if (period == TimePeriod.ThisMonth || period == TimePeriod.LastMonth || 
                     period == TimePeriod.Last30Days)
            {
                // Daily points for monthly view
                var totalDays = (int)(endDate - startDate).TotalDays;
                var interval = Math.Max(1, totalDays / numberOfPoints);
                
                for (int i = 0; i <= numberOfPoints; i++)
                {
                    points.Add(startDate.AddDays(i * interval));
                }
            }
            else
            {
                // Monthly points for longer periods
                var totalMonths = ((endDate.Year - startDate.Year) * 12) + endDate.Month - startDate.Month;
                var interval = Math.Max(1, totalMonths / numberOfPoints);
                
                for (int i = 0; i <= numberOfPoints; i++)
                {
                    points.Add(startDate.AddMonths(i * interval));
                }
            }
            
            return points;
        }
    }
} 