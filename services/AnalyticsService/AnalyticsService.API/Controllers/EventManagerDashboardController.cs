using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using AnalyticsService.Application.Interfaces;
using AnalyticsService.Application.DTOs.Requests;
using SharedPref.Enums;
using System.Security.Claims;
using Microsoft.Extensions.Logging;

using Microsoft.AspNetCore.SignalR;
using AnalyticsService.API.Hubs;

using static AnalyticsService.API.Controllers.AdminDashboardController;


namespace AnalyticsService.API.Controllers
{
    [ApiController]
    [Route("api/analytics/eventManager")]
    [Authorize(Roles = "Admin,EventManager")]
    public class EventManagerDashboardController : ControllerBase
    {
        private readonly IAnalyticsService _analyticsService;

        private readonly ILogger<EventManagerDashboardController> _logger;
        private readonly IHubContext<AnalyticsHub> _analyticsHubContext;


        public EventManagerDashboardController(IAnalyticsService analyticsService, ILogger<EventManagerDashboardController> logger, IHubContext<AnalyticsHub> analyticsHubContext)
        {
            try
            {
                _logger = logger;
                _logger?.LogInformation("EventManagerDashboardController constructor started");
                
                _analyticsService = analyticsService ?? throw new ArgumentNullException(nameof(analyticsService));
                
                _logger?.LogInformation("EventManagerDashboardController constructor completed successfully");
                _analyticsHubContext = analyticsHubContext;
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Error in EventManagerDashboardController constructor");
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
            return Ok("EventManager controller alive!");
        }

        /// <summary>
        /// DEBUG: No Auth test - bypasses all authentication
        /// </summary>
        [HttpGet("debug/no-auth")]
        [AllowAnonymous]
        public IActionResult TestNoAuth()
        {
            try
            {
                _logger?.LogInformation("TestNoAuth called");
                return Ok(new { 
                    Message = "EventManager controller working without auth!", 
                    Timestamp = DateTime.UtcNow,
                    Controller = "EventManagerDashboard"
                });
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Error in TestNoAuth");
                return BadRequest(new { Error = ex.Message });
            }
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
                    Message = "EventManager DI test",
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
        /// DEBUG: Get JWT claims to verify token content
        /// </summary>
        [HttpGet("debug/claims")]
        public IActionResult GetClaims()
        {
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            return Ok(new { Claims = userId });
        }

        /// <summary>
        /// DEBUG: Test authentication and claims parsing
        /// </summary>
        [HttpGet("debug/auth-test")]
        [AllowAnonymous]
        public IActionResult TestAuthentication()
        {
            try
            {
                var isAuthenticated = User.Identity?.IsAuthenticated ?? false;
                var claims = User.Claims.Select(c => new { Type = c.Type, Value = c.Value }).ToList();
                
                // Try to get the claims we need
                var nameIdentifierClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var subClaim = User.FindFirst("sub")?.Value;
                var roleClaims = User.FindAll(ClaimTypes.Role).Select(c => c.Value).ToList();
                var rolesClaim = User.FindFirst("roles")?.Value;
                
                return Ok(new { 
                    IsAuthenticated = isAuthenticated,
                    AllClaims = claims,
                    NameIdentifier = nameIdentifierClaim ?? "null",
                    SubClaim = subClaim ?? "null", 
                    RoleClaims = roleClaims,
                    RolesClaim = rolesClaim ?? "null",
                    ClaimsCount = claims.Count,
                    Message = "Authentication state check"
                });
            }
            catch (Exception ex)
            {
                return Ok(new { 
                    Error = ex.Message,
                    StackTrace = ex.StackTrace,
                    Message = "Error during auth test"
                });
            }
        }

        /// <summary>
        /// DEBUG: Simple test endpoint without complex logic
        /// </summary>
        [HttpGet("debug/test")]
        public IActionResult TestSimple()
        {
            try
            {
                var eventManagerId = GetCurrentEventManagerId();
                return Ok(new { 
                    Message = "EventManager controller is working!", 
                    EventManagerId = eventManagerId,
                    Timestamp = DateTime.UtcNow 
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new { Error = ex.Message, StackTrace = ex.StackTrace });
            }
        }

        /// <summary>
        /// DEBUG: Test dashboard without service layer
        /// </summary>
        [HttpGet("debug/dashboard-simple")]
        public IActionResult TestDashboardSimple()
        {
            try
            {
                var eventManagerId = GetCurrentEventManagerId();
                
                // Return mock data without calling service
                var mockDashboard = new
                {
                    EventManagerId = eventManagerId,
                    TotalEvents = 0,
                    TotalRevenue = 0,
                    Message = "Mock dashboard data - service layer bypassed",
                    GeneratedAt = DateTime.UtcNow
                };
                
                return Ok(new { IsSuccess = true, Data = mockDashboard });
            }
            catch (Exception ex)
            {
                return BadRequest(new { Error = ex.Message, StackTrace = ex.StackTrace });
            }
        }

        /// <summary>
        /// Get comprehensive event manager dashboard with overview, financial data, and event analytics
        /// </summary>
        [HttpGet("dashboard")]
        public async Task<IActionResult> GetEventManagerDashboard([FromQuery] DashboardFilterDto filter)
        {
            var eventManagerId = GetCurrentEventManagerId();
            var result = await _analyticsService.GetEventManagerDashboardAsync(eventManagerId, filter);
            if (result.IsSuccess)
            {
                await _analyticsHubContext.Clients.All.SendAsync("OnEventManagerDashboard", result.Data);
                return Ok(result);
            }
            return StatusCode(result.StatusCode, result);
        }

        /// <summary>
        /// Get revenue analytics for all events managed by current event manager
        /// </summary>
        [HttpGet("revenue")]
        public async Task<IActionResult> GetEventManagerRevenue([FromQuery] RevenueFilterDto filter)
        {
            var eventManagerId = GetCurrentEventManagerId();
            var result = await _analyticsService.GetEventManagerRevenueAsync(eventManagerId, filter);
            if (result.IsSuccess)
            {
                await _analyticsHubContext.Clients.All.SendAsync("OnEventManagerRevenue", result.Data);
                return Ok(result);
            }
            return StatusCode(result.StatusCode, result);
        }

        /// <summary>
        /// Get ticket statistics for all events managed by current event manager
        /// </summary>
        [HttpGet("tickets/stats")]
        public async Task<IActionResult> GetTicketStatistics([FromQuery] AnalyticsFilterDto filter)
        {
            var eventManagerId = GetCurrentEventManagerId();
            var result = await _analyticsService.GetEventManagerTicketStatsAsync(eventManagerId, filter);
            if (result.IsSuccess)
            {
                await _analyticsHubContext.Clients.All.SendAsync("OnEventManagerTicketStats", result.Data);
                return Ok(result);
            }
            return StatusCode(result.StatusCode, result);
        }

        /// <summary>
        /// Get upcoming events for current event manager
        /// </summary>
        [HttpGet("events/upcoming")]
        public async Task<IActionResult> GetUpcomingEvents()
        {
            var eventManagerId = GetCurrentEventManagerId();
            var result = await _analyticsService.GetEventManagerUpcomingEventsAsync(eventManagerId);
            if (result.IsSuccess)
            {
                await _analyticsHubContext.Clients.All.SendAsync("OnEventManagerUpcomingEvents", result.Data);
                return Ok(result);
            }
            return StatusCode(result.StatusCode, result);
        }

        /// <summary>
        /// Get real-time overview for current event manager
        /// </summary>
        [HttpGet("realtime/overview")]
        public async Task<IActionResult> GetRealTimeOverview()
        {
            var eventManagerId = GetCurrentEventManagerId();
            var result = await _analyticsService.GetRealTimeEventManagerOverviewAsync(eventManagerId);
            if (result.IsSuccess)
            {
                await _analyticsHubContext.Clients.All.SendAsync("OnEventManagerRealtimeOverview", result.Data);
                return Ok(result);
            }
            return StatusCode(result.StatusCode, result);
        }

        /// <summary>
        /// Compare performance between two time periods for current event manager
        /// </summary>
        [HttpPost("performance/compare")]
        public async Task<IActionResult> ComparePerformance([FromBody] ComparePerformanceRequest request)
        {
            var eventManagerId = GetCurrentEventManagerId();
            var result = await _analyticsService.CompareEventManagerPerformanceAsync(
                eventManagerId, request.CurrentPeriod, request.ComparisonPeriod);
            if (result.IsSuccess)
            {
                await _analyticsHubContext.Clients.All.SendAsync("OnEventManagerPerformanceComparison", result.Data);
                return Ok(result);
            }
            return StatusCode(result.StatusCode, result);
        }

        /// <summary>
        /// Get revenue analytics for a specific event (owner or co-manager only)
        /// </summary>
        [HttpGet("events/{eventId}/revenue")]
        public async Task<IActionResult> GetEventRevenue(Guid eventId, [FromQuery] AnalyticsFilterDto filter)
        {
            var eventManagerId = GetCurrentEventManagerId();
            
            // Check authorization: must be owner or co-manager of this event
            var isAuthorized = await _analyticsService.IsEventManagerAuthorizedForEventAsync(eventManagerId, eventId);
            if (!isAuthorized)
            {
                return Forbid("You are not authorized to view analytics for this event.");
            }
            
            var result = await _analyticsService.GetEventRevenueAnalyticsAsync(eventId, filter);
            
            if (result.IsSuccess)
            {
                await _analyticsHubContext.Clients.All.SendAsync("OnEventRevenueAnalytics", result.Data);
                return Ok(result);
            }
            
            return StatusCode(result.StatusCode, result);
        }

        /// <summary>
        /// Get ticket analytics for a specific event (owner or co-manager only)
        /// </summary>
        [HttpGet("events/{eventId}/tickets")]
        public async Task<IActionResult> GetEventTicketAnalytics(Guid eventId, [FromQuery] AnalyticsFilterDto filter)
        {
            var eventManagerId = GetCurrentEventManagerId();
            
            // Check authorization: must be owner or co-manager of this event
            var isAuthorized = await _analyticsService.IsEventManagerAuthorizedForEventAsync(eventManagerId, eventId);
            if (!isAuthorized)
            {
                return Forbid("You are not authorized to view analytics for this event.");
            }
            
            var result = await _analyticsService.GetEventTicketAnalyticsAsync(eventId, filter);
            
            if (result.IsSuccess)
            {
                await _analyticsHubContext.Clients.All.SendAsync("OnEventTicketAnalytics", result.Data);
                return Ok(result);
            }
            
            return StatusCode(result.StatusCode, result);
        }

        /// <summary>
        /// Get activities for a specific event (owner or co-manager only)
        /// </summary>
        [HttpGet("events/{eventId}/activities")]
        public async Task<IActionResult> GetEventActivities(Guid eventId, [FromQuery] AnalyticsFilterDto filter)
        {
            var eventManagerId = GetCurrentEventManagerId();
            
            // Check authorization: must be owner or co-manager of this event
            var isAuthorized = await _analyticsService.IsEventManagerAuthorizedForEventAsync(eventManagerId, eventId);
            if (!isAuthorized)
            {
                return Forbid("You are not authorized to view analytics for this event.");
            }
            
            var result = await _analyticsService.GetEventActivitiesAsync(eventId, filter);
            
            if (result.IsSuccess)
            {
                await _analyticsHubContext.Clients.All.SendAsync("OnEventActivitiesAnalytics", result.Data);
                return Ok(result);
            }
            
            return StatusCode(result.StatusCode, result);
        }

        /// <summary>
        /// Get news analytics for all news authored by current event manager
        /// </summary>
        [HttpGet("news/analytics")]
        public async Task<IActionResult> GetEventManagerStaticNews([FromQuery] DashboardFilterDto filter)
        {
            var eventManagerId = GetCurrentEventManagerId();
            var result = await _analyticsService.GetEventManagerStaticNewsAsync(eventManagerId, filter);
            if (result.IsSuccess)
            {
                await _analyticsHubContext.Clients.All.SendAsync("OnEventManagerStaticNews", result.Data);
                return Ok(result);
            }
            return StatusCode(result.StatusCode, result);
        }

        /// <summary>
        /// Get check-in/attendance analytics for all events managed by current event manager
        /// </summary>
        [HttpGet("checkin/analytics")]
        public async Task<IActionResult> GetEventManagerCheckInAnalytics([FromQuery] DashboardFilterDto filter)
        {
            var eventManagerId = GetCurrentEventManagerId();
            var result = await _analyticsService.GetEventManagerCheckInAnalyticsAsync(eventManagerId, filter);
            if (result.IsSuccess)
            {
                await _analyticsHubContext.Clients.All.SendAsync("OnEventManagerCheckInAnalytics", result.Data);
                return Ok(result);
            }
            return StatusCode(result.StatusCode, result);
        }

        /// <summary>
        /// Get all events where current event manager is owner or co-manager
        /// </summary>
        [HttpGet("events/list")]
        public async Task<IActionResult> GetEventManagerEvents()
        {
            var eventManagerId = GetCurrentEventManagerId();
            var result = await _analyticsService.GetEventManagerEventsAsync(eventManagerId);
            if (result.IsSuccess)
            {
                return Ok(result);
            }
            return StatusCode(result.StatusCode, result);
        }

        /// <summary>
        /// Get detailed analytics for a specific event (dashboard thu nhỏ)
        /// </summary>
        [HttpGet("events/{eventId}/analytics")]
        public async Task<IActionResult> GetEventStatisticsByEventId(Guid eventId)
        {
            var eventManagerId = GetCurrentEventManagerId();
            var result = await _analyticsService.GetEventStatisticsByEventIdAsync(eventManagerId, eventId);
            if (result.IsSuccess)
            {
                return Ok(result);
            }
            return StatusCode(result.StatusCode, result);
        }



        /// <summary>
        /// Export event manager analytics to Excel
        /// </summary>
        [HttpPost("analytics/export/excel")]
        public async Task<IActionResult> ExportAnalyticsToExcel([FromBody] ExportAnalyticsRequest request)
        {
            var eventManagerId = GetCurrentEventManagerId();
            
            // If no analytics data provided, fetch fresh data based on type
            if (request.AnalyticsData == null)
            {
                var filter = request.Filter ?? new AnalyticsFilterDto();
                
                switch (request.AnalyticsType.ToLower())
                {
                    case "revenue":
                        var revenueFilter = new RevenueFilterDto
                        {
                            Period = filter.Period,
                            CustomStartDate = filter.CustomStartDate,
                            CustomEndDate = filter.CustomEndDate,
                            GroupBy = filter.GroupBy
                        };
                        var revenueResult = await _analyticsService.GetEventManagerRevenueAsync(eventManagerId, revenueFilter);
                        if (revenueResult.IsSuccess)
                            request.AnalyticsData = revenueResult.Data;
                        break;
                        
                    case "tickets":
                        var ticketResult = await _analyticsService.GetEventManagerTicketStatsAsync(eventManagerId, filter);
                        if (ticketResult.IsSuccess)
                            request.AnalyticsData = ticketResult.Data;
                        break;
                        
                    case "dashboard":
                        var dashboardFilter = new DashboardFilterDto
                        {
                            Period = filter.Period,
                            CustomStartDate = filter.CustomStartDate,
                            CustomEndDate = filter.CustomEndDate,
                            GroupBy = filter.GroupBy
                        };
                        var dashboardResult = await _analyticsService.GetEventManagerDashboardAsync(eventManagerId, dashboardFilter);
                        if (dashboardResult.IsSuccess)
                            request.AnalyticsData = dashboardResult.Data;
                        break;
                        
                    default:
                        return BadRequest(new { Error = $"Unsupported analytics type: {request.AnalyticsType}" });
                }
            }
            
            // Use EventManager-specific export method
            var result = await _analyticsService.ExportEventManagerAnalyticsToExcelAsync(eventManagerId, request.AnalyticsType, request.AnalyticsData!, request.Language);
            
            if (result.IsSuccess)
                return File(result.Data!, "text/csv", 
                    $"eventmanager-analytics-{request.AnalyticsType}-{DateTime.Now:yyyyMMdd}.csv");
            
            return StatusCode(result.StatusCode, result);
        }



        /// <summary>
        /// Export all EventManager data to Excel with multiple sheets
        /// </summary>
        [HttpGet("analytics/export/excel")]
        public async Task<IActionResult> QuickExportAnalyticsToExcel([FromQuery] Language language = Language.Default)
        {
            var eventManagerId = GetCurrentEventManagerId();
            var result = await _analyticsService.ExportAllEventManagerDataToExcelAsync(eventManagerId, language);
            
            if (result.IsSuccess)
                return File(result.Data!, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                    $"eventmanager-all-data-{DateTime.Now:yyyyMMdd}.xlsx");
            
            return StatusCode(result.StatusCode, result);
        }

        /// <summary>
        /// Quick export analytics to Excel with filter only (no need to provide data)
        /// </summary>
        //[HttpGet("analytics/export/excel")]
        //public async Task<IActionResult> QuickExportAnalyticsToExcel([FromQuery] string analyticsType, [FromQuery] AnalyticsFilterDto filter, [FromQuery] Language language = Language.Default)
        //{
        //    var eventManagerId = GetCurrentEventManagerId();
        //    object analyticsData;
            
        //    switch (analyticsType.ToLower())
        //    {
        //        case "revenue":
        //            var revenueFilter = new RevenueFilterDto
        //            {
        //                Period = filter.Period,
        //                CustomStartDate = filter.CustomStartDate,
        //                CustomEndDate = filter.CustomEndDate,
        //                GroupBy = filter.GroupBy
        //            };
        //            var revenueResult = await _analyticsService.GetEventManagerRevenueAsync(eventManagerId, revenueFilter);
        //            if (!revenueResult.IsSuccess)
        //                return StatusCode(revenueResult.StatusCode, revenueResult);
        //            analyticsData = revenueResult.Data!;
        //            break;
                    
        //        case "tickets":
        //            var ticketResult = await _analyticsService.GetEventManagerTicketStatsAsync(eventManagerId, filter);
        //            if (!ticketResult.IsSuccess)
        //                return StatusCode(ticketResult.StatusCode, ticketResult);
        //            analyticsData = ticketResult.Data!;
        //            break;
                    
        //        case "dashboard":
        //            var dashboardFilter = new DashboardFilterDto
        //            {
        //                Period = filter.Period,
        //                CustomStartDate = filter.CustomStartDate,
        //                CustomEndDate = filter.CustomEndDate,
        //                GroupBy = filter.GroupBy
        //            };
        //            var dashboardResult = await _analyticsService.GetEventManagerDashboardAsync(eventManagerId, dashboardFilter);
        //            if (!dashboardResult.IsSuccess)
        //                return StatusCode(dashboardResult.StatusCode, dashboardResult);
        //            analyticsData = dashboardResult.Data!;
        //            break;
                    
        //        default:
        //            return BadRequest(new { Error = $"Unsupported analytics type: {analyticsType}" });
        //    }
            
        //    // Use EventManager-specific export method
        //    var result = await _analyticsService.ExportEventManagerAnalyticsToExcelAsync(eventManagerId, analyticsType, analyticsData, language);
            
        //    if (result.IsSuccess)
        //        return File(result.Data!, "text/csv", 
        //            $"eventmanager-analytics-{analyticsType}-{DateTime.Now:yyyyMMdd}.csv");
            
        //    return StatusCode(result.StatusCode, result);
        //}

        #region Helper Methods

        private string GetCurrentEventManagerId()
        {       
            // Check if user is authenticated
            if (!User.Identity?.IsAuthenticated == true)
            {
                _logger?.LogWarning("User is not authenticated");
                throw new UnauthorizedAccessException("User is not authenticated");
            }
            
            // Try multiple claim types for user ID
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? User.FindFirst("sub")?.Value;
            
            if (string.IsNullOrEmpty(userIdClaim))
            {
                var allClaims = User.Claims.Select(c => $"{c.Type}: {c.Value}").ToList();
                throw new UnauthorizedAccessException("Unable to determine current event manager ID from JWT claims");
            }
            
            var userId = _analyticsService.GetUserIdAsync(userIdClaim).Result;
            return userId;  // Return as string to match Event.CreatedBy field
        }

        #endregion
    }

    // Request DTOs specific to Event Manager
    public class ComparePerformanceRequest
    {
        public TimePeriod CurrentPeriod { get; set; } = TimePeriod.ThisMonth;
        public TimePeriod ComparisonPeriod { get; set; } = TimePeriod.LastMonth;
    }


} 