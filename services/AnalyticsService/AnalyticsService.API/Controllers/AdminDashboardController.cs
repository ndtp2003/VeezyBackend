using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using AnalyticsService.Application.Interfaces;
using AnalyticsService.Application.DTOs.Requests;
using SharedPref.Enums;
using Microsoft.AspNetCore.SignalR;
using AnalyticsService.API.Hubs;

namespace AnalyticsService.API.Controllers
{
    [ApiController]
    [Route("api/analytics/admin")]
    [Authorize(Roles = "Admin")]
    public class AdminDashboardController : ControllerBase
    {
        private readonly IAnalyticsService _analyticsService;
        private readonly IHubContext<AnalyticsHub> _analyticsHubContext;

        public AdminDashboardController(IAnalyticsService analyticsService, ILogger<AdminDashboardController> logger, IHubContext<AnalyticsHub> analyticsHubContext)
        {
            try
            {
                logger?.LogInformation("AdminDashboardController constructor started");
                _analyticsService = analyticsService ?? throw new ArgumentNullException(nameof(analyticsService));
                logger?.LogInformation("AdminDashboardController constructor completed successfully");
                _analyticsHubContext = analyticsHubContext;
            }
            catch (Exception ex)
            {
                logger?.LogError(ex, "Error in AdminDashboardController constructor");
                throw;
            }
        }

        /// <summary>
        /// DEBUG: Super simple test - no dependencies
        /// </summary>
        [HttpGet("debug/simple")]
        [AllowAnonymous]
        public IActionResult TestSuperSimple()
        {
            return Ok("Admin controller alive!");
        }

        /// <summary>
        /// DEBUG: No Auth test - bypasses all authentication
        /// </summary>
        [HttpGet("debug/no-auth")]
        [AllowAnonymous]
        public IActionResult TestNoAuth()
        {
            return Ok(new { 
                Message = "Admin controller working without auth!", 
                Timestamp = DateTime.UtcNow,
                Controller = "AdminDashboard"
            });
        }

        /// <summary>
        /// DEBUG: Test constructor and DI only
        /// </summary>
        [HttpGet("debug/di-test")]
        [AllowAnonymous]
        public IActionResult TestDependencies()
        {
            try
            {
                var hasService = _analyticsService != null;
                var serviceType = _analyticsService?.GetType().Name ?? "null";
                
                return Ok(new { 
                    Message = "Admin DI test",
                    HasAnalyticsService = hasService,
                    ServiceType = serviceType,
                    Timestamp = DateTime.UtcNow
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new { 
                    Error = "DI Error",
                    Message = ex.Message,
                    StackTrace = ex.StackTrace
                });
            }
        }

        /// <summary>
        /// Get comprehensive admin dashboard with system overview, financial data, user and event statistics
        /// </summary>
        [HttpGet("dashboard")]
        public async Task<IActionResult> GetAdminDashboard([FromQuery] DashboardFilterDto filter)
        {
            var result = await _analyticsService.GetAdminDashboardAsync(filter);
            if (result.IsSuccess)
            {
                await _analyticsHubContext.Clients.All.SendAsync("OnAdminDashboard", result.Data);
                return Ok(result);
            }
            return StatusCode(result.StatusCode, result);
        }

        /// <summary>
        /// Get detailed user analytics including growth, demographics, and activity metrics
        /// </summary>
        /// 

        [HttpGet("users/analytics")]
        public async Task<IActionResult> GetUserAnalytics([FromQuery] AnalyticsFilterDto filter)
        {
            var result = await _analyticsService.GetUserAnalyticsAsync(filter);
            if (result.IsSuccess)
            {
                await _analyticsHubContext.Clients.All.SendAsync("OnUserAnalytics", result.Data);
                return Ok(result);
            }
            return StatusCode(result.StatusCode, result);
        }

        /// <summary>
        /// Get detailed event analytics including performance, categories, and approval metrics
        /// </summary>
        [HttpGet("events/analytics")]
        public async Task<IActionResult> GetEventAnalytics([FromQuery] EventAnalyticsFilterDto filter)
        {
            var result = await _analyticsService.GetEventAnalyticsAsync(filter);
            if (result.IsSuccess)
            {
                await _analyticsHubContext.Clients.All.SendAsync("OnEventAnalytics", result.Data);
                return Ok(result);
            }
            return StatusCode(result.StatusCode, result);
        }

        /// <summary>
        /// Get comprehensive financial analytics including platform revenue and fees
        /// </summary>
        [HttpGet("financial/analytics")]
        public async Task<IActionResult> GetFinancialAnalytics([FromQuery] RevenueFilterDto filter)
        {
            var result = await _analyticsService.GetFinancialAnalyticsAsync(filter);
            if (result.IsSuccess)
            {
                await _analyticsHubContext.Clients.All.SendAsync("OnFinancialAnalytics", result.Data);
                return Ok(result);
            }
            return StatusCode(result.StatusCode, result);
        }

        /// <summary>
        /// Get comprehensive news analytics including approval metrics, growth trends, and top news
        /// </summary>
        [HttpGet("news/analytics")]
        public async Task<IActionResult> GetNewsAnalytics([FromQuery] AnalyticsFilterDto filter)
        {
            var result = await _analyticsService.GetNewsAnalyticsAsync(filter);
            if (result.IsSuccess)
            {
                await _analyticsHubContext.Clients.All.SendAsync("OnNewsAnalytics", result.Data);
                return Ok(result);
            }
            return StatusCode(result.StatusCode, result);
        }

        /// <summary>
        /// Get real-time system overview for live monitoring
        /// </summary>
        //[HttpGet("realtime/overview")]
        //public async Task<IActionResult> GetRealTimeSystemOverview()
        //{
        //    var result = await _analyticsService.GetRealTimeSystemOverviewAsync();
        //    if (result.IsSuccess)
        //    {
        //        await _analyticsHubContext.Clients.All.SendAsync("OnAdminRealtimeOverview", result.Data);
        //        return Ok(result);
        //    }
        //    return StatusCode(result.StatusCode, result);
        //}

        [HttpGet("realtime/overview")]
        public async Task<IActionResult> GetRealTimeSystemOverview([FromQuery] OverViewAnalyticsFilterDto filter)
        {
            var result = await _analyticsService.GetRealTimeSystemOverviewAsync(filter);
            if (result.IsSuccess)
            {
                await _analyticsHubContext.Clients.All.SendAsync("OnAdminRealtimeOverview", result.Data);
                return Ok(result);
            }
            return StatusCode(result.StatusCode, result);
        }

        /// <summary>
        /// Compare revenue between two different time periods
        /// </summary>
        [HttpPost("revenue/compare")]
        public async Task<IActionResult> CompareRevenuePeriods([FromBody] CompareRevenueRequest request)
        {
            var result = await _analyticsService.CompareRevenuePeriodsAsync(request.CurrentFilter, request.ComparisonFilter);
            if (result.IsSuccess)
            {
                await _analyticsHubContext.Clients.All.SendAsync("OnRevenueComparison", result.Data);
                return Ok(result);
            }
            return StatusCode(result.StatusCode, result);
        }

        /// <summary>
        /// Export all analytics data to Excel without any parameters
        /// </summary>
        [HttpGet("analytics/export/excel")]
        public async Task<IActionResult> QuickExportAnalyticsToExcel([FromQuery] Language language = Language.Default)
        {
            var result = await _analyticsService.ExportAllDataToExcelAsync(language);
            
            if (result.IsSuccess)
                return File(result.Data!, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                    $"admin-all-data-{DateTime.Now:yyyyMMdd}.xlsx");
            
            return StatusCode(result.StatusCode, result);
        }

        /// <summary>
        /// Quick export analytics to CSV with filter only (no need to provide data)
        /// </summary>
        //[HttpGet("analytics/export/excel")]
        //public async Task<IActionResult> QuickExportAnalyticsToExcel([FromQuery] string analyticsType, [FromQuery] AnalyticsFilterDto filter, [FromQuery] Language language = Language.Default)
        //{
        //    if (string.IsNullOrEmpty(analyticsType) || analyticsType.ToLower() == "all")
        //    {
        //        var allAnalyticsData = new Dictionary<string, object>();

        //        var userResult = await _analyticsService.GetUserAnalyticsAsync(filter);
        //        if (userResult.IsSuccess)
        //            allAnalyticsData.Add("users", userResult.Data!);

        //        var eventsFilter = new EventAnalyticsFilterDto
        //        {
        //            Period = filter.Period,
        //            CustomStartDate = filter.CustomStartDate,
        //            CustomEndDate = filter.CustomEndDate,
        //            GroupBy = filter.GroupBy
        //        };
        //        var eventResult = await _analyticsService.GetEventAnalyticsAsync(eventsFilter);
        //        if (eventResult.IsSuccess)
        //            allAnalyticsData.Add("events", eventResult.Data!);

        //        var financialFilter = new RevenueFilterDto
        //        {
        //            Period = filter.Period,
        //            CustomStartDate = filter.CustomStartDate,
        //            CustomEndDate = filter.CustomEndDate,
        //            GroupBy = filter.GroupBy
        //        };
        //        var financialResult = await _analyticsService.GetFinancialAnalyticsAsync(financialFilter);
        //        if (financialResult.IsSuccess)
        //            allAnalyticsData.Add("financial", financialResult.Data!);

        //        if (allAnalyticsData.Count == 0)
        //            return BadRequest(new { Error = "No data" });

        //        var result = await _analyticsService.ExportAnalyticsToExcelAsync("all", allAnalyticsData, language);

        //        if (result.IsSuccess)
        //            return File(result.Data!, "text/csv",
        //                $"admin-analytics-all-{DateTime.Now:yyyyMMdd}.csv");

        //        return StatusCode(result.StatusCode, result);
        //    }

        //    object analyticsData;

        //    switch (analyticsType.ToLower())
        //    {
        //        case "users":
        //            var userResult = await _analyticsService.GetUserAnalyticsAsync(filter);
        //            if (!userResult.IsSuccess)
        //                return StatusCode(userResult.StatusCode, userResult);
        //            analyticsData = userResult.Data!;
        //            break;

        //        case "events":
        //            var eventsFilter = new EventAnalyticsFilterDto
        //            {
        //                Period = filter.Period,
        //                CustomStartDate = filter.CustomStartDate,
        //                CustomEndDate = filter.CustomEndDate,
        //                GroupBy = filter.GroupBy
        //            };
        //            var eventResult = await _analyticsService.GetEventAnalyticsAsync(eventsFilter);
        //            if (!eventResult.IsSuccess)
        //                return StatusCode(eventResult.StatusCode, eventResult);
        //            analyticsData = eventResult.Data!;
        //            break;

        //        case "financial":
        //            var financialFilter = new RevenueFilterDto
        //            {
        //                Period = filter.Period,
        //                CustomStartDate = filter.CustomStartDate,
        //                CustomEndDate = filter.CustomEndDate,
        //                GroupBy = filter.GroupBy
        //            };
        //            var financialResult = await _analyticsService.GetFinancialAnalyticsAsync(financialFilter);
        //            if (!financialResult.IsSuccess)
        //                return StatusCode(financialResult.StatusCode, financialResult);
        //            analyticsData = financialResult.Data!;
        //            break;

        //        default:
        //            return BadRequest(new { Error = $"Unsupported analytics type: {analyticsType}. Supported types: users, events, financial, all" });
        //    }

        //    var singleResult = await _analyticsService.ExportAnalyticsToExcelAsync(analyticsType, analyticsData, language);

        //    if (singleResult.IsSuccess)
        //        return File(singleResult.Data!, "text/csv",
        //            $"admin-analytics-{analyticsType}-{DateTime.Now:yyyyMMdd}.csv");

        //    return StatusCode(singleResult.StatusCode, singleResult);
        //}

        /// <summary>
        /// Export analytics data to CSV
        /// </summary>
        [HttpPost("analytics/export/excel")]
        public async Task<IActionResult> ExportAnalyticsToExcel([FromBody] ExportAnalyticsRequest request)
        {
            // If no analytics data provided, fetch fresh data based on type
            if (request.AnalyticsData == null)
            {
                var filter = request.Filter ?? new AnalyticsFilterDto();
                
                switch (request.AnalyticsType.ToLower())
                {
                    case "users":
                        var userResult = await _analyticsService.GetUserAnalyticsAsync(filter);
                        if (userResult.IsSuccess)
                            request.AnalyticsData = userResult.Data;
                        break;
                        
                    case "events":
                        var eventsFilter = new EventAnalyticsFilterDto
                        {
                            Period = filter.Period,
                            CustomStartDate = filter.CustomStartDate,
                            CustomEndDate = filter.CustomEndDate,
                            GroupBy = filter.GroupBy
                        };
                        var eventResult = await _analyticsService.GetEventAnalyticsAsync(eventsFilter);
                        if (eventResult.IsSuccess)
                            request.AnalyticsData = eventResult.Data;
                        break;
                        
                    case "financial":
                        var financialFilter = new RevenueFilterDto
                        {
                            Period = filter.Period,
                            CustomStartDate = filter.CustomStartDate,
                            CustomEndDate = filter.CustomEndDate,
                            GroupBy = filter.GroupBy
                        };
                        var financialResult = await _analyticsService.GetFinancialAnalyticsAsync(financialFilter);
                        if (financialResult.IsSuccess)
                            request.AnalyticsData = financialResult.Data;
                        break;
                        
                    default:
                        return BadRequest(new { Error = $"Unsupported analytics type: {request.AnalyticsType}" });
                }
            }
            
            var result = await _analyticsService.ExportAnalyticsToExcelAsync(request.AnalyticsType, request.AnalyticsData!, request.Language);
            
            if (result.IsSuccess)
                return File(result.Data!, "text/csv", 
                    $"admin-analytics-{request.AnalyticsType}-{DateTime.Now:yyyyMMdd}.csv");
            
            return StatusCode(result.StatusCode, result);
        }
    }

    // Request DTOs for complex operations
    public class CompareRevenueRequest
    {
        public RevenueFilterDto CurrentFilter { get; set; } = new();
        public RevenueFilterDto ComparisonFilter { get; set; } = new();
    }



    public class ExportAnalyticsRequest
    {
        public string AnalyticsType { get; set; } = string.Empty;
        public object? AnalyticsData { get; set; }
        public AnalyticsFilterDto? Filter { get; set; }
        public SharedPref.Enums.Language Language { get; set; } = SharedPref.Enums.Language.Default;
    }
} 