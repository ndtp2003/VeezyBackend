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
        /// Get real-time system overview for live monitoring
        /// </summary>
        [HttpGet("realtime/overview")]
        public async Task<IActionResult> GetRealTimeSystemOverview()
        {
            var result = await _analyticsService.GetRealTimeSystemOverviewAsync();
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
        /// Export admin dashboard data to PDF
        /// </summary>
        [HttpPost("dashboard/export/pdf")]
        public async Task<IActionResult> ExportDashboardToPdf([FromBody] ExportDashboardRequest request)
        {
            var result = await _analyticsService.ExportDashboardToPdfAsync("admin", request.DashboardData);
            if (result.IsSuccess)
            {
                await _analyticsHubContext.Clients.All.SendAsync("OnDashboardExported", result.Data);
                return File(result.Data!, "application/pdf", $"admin-dashboard-{DateTime.Now:yyyyMMdd}.pdf");
            }
            return StatusCode(result.StatusCode, result);
        }

        /// <summary>
        /// Export analytics data to Excel
        /// </summary>
        [HttpPost("analytics/export/excel")]
        public async Task<IActionResult> ExportAnalyticsToExcel([FromBody] ExportAnalyticsRequest request)
        {
            var result = await _analyticsService.ExportAnalyticsToExcelAsync(request.AnalyticsType, request.AnalyticsData);
            
            if (result.IsSuccess)
                return File(result.Data!, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", 
                    $"analytics-{request.AnalyticsType}-{DateTime.Now:yyyyMMdd}.xlsx");
            
            return StatusCode(result.StatusCode, result);
        }
    }

    // Request DTOs for complex operations
    public class CompareRevenueRequest
    {
        public RevenueFilterDto CurrentFilter { get; set; } = new();
        public RevenueFilterDto ComparisonFilter { get; set; } = new();
    }

    public class ExportDashboardRequest
    {
        public object DashboardData { get; set; } = new();
        public string ExportFormat { get; set; } = "pdf";
    }

    public class ExportAnalyticsRequest
    {
        public string AnalyticsType { get; set; } = string.Empty;
        public object AnalyticsData { get; set; } = new();
        public string ExportFormat { get; set; } = "excel";
    }
} 