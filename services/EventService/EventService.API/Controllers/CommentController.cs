using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using EventService.Application.DTOs.Requests;
using EventService.Application.Interfaces;
using System.Security.Claims;
using System.Text.Json;
using System.Net.Http;
using Microsoft.AspNetCore.SignalR;
using SharedPref.Hubs;
using EventService.Application.Common;
using EventService.Application.DTOs.Responses;

namespace EventService.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class CommentController : ControllerBase
    {
        private readonly IEventService _eventService;
        private readonly ILogger<CommentController> _logger;
        private readonly HttpClient _httpClient;
        private readonly IHubContext<CommentHub> _commentHubContext;

        public CommentController(IEventService eventService, ILogger<CommentController> logger, HttpClient httpClient, IHubContext<CommentHub> commentHubContext)
        {
            _eventService = eventService;
            _logger = logger;
            _httpClient = httpClient;
            _commentHubContext = commentHubContext;
        }

        [HttpPost]
        [Authorize]
        public async Task<IActionResult> CreateComment([FromBody] CreateCommentDto createCommentDto)
        {
            try
            {
                _logger.LogInformation("[CreateComment] Start. Request body: {RequestBody}", JsonSerializer.Serialize(createCommentDto));
                
                // Log all claims from the token
                _logger.LogInformation("[CreateComment] All claims from token:");
                foreach (var claim in User.Claims)
                {
                    _logger.LogInformation("[CreateComment] Claim Type: {ClaimType}, Value: {ClaimValue}", claim.Type, claim.Value);
                }


            var accountId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            _logger.LogInformation("[CreateComment] AccountId from token: {AccountId}", accountId);
            if (string.IsNullOrEmpty(accountId))
            {
                _logger.LogWarning("[CreateComment] Unauthorized: Missing accountId in token");
                return Unauthorized();
            }
            var user = await _eventService.GetUserByAccountId(accountId);
            if (user == null)
            {
                _logger.LogWarning("[CreateComment] User not found for accountId {AccountId}", accountId);
                return Unauthorized();
            }
            var userId = user.UserId.ToString();
            _logger.LogInformation("[CreateComment] Calling EventService.CreateCommentAsync with userId: {UserId}", userId);
            var result = await _eventService.CreateCommentAsync(createCommentDto, accountId);
            _logger.LogInformation("[CreateComment] Service result: {Result}", JsonSerializer.Serialize(result));

                if (result.Flag)
                {
                    await _commentHubContext.Clients.All.SendAsync("OnCommentCreated", result.Data);
                }
                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[CreateComment] Error occurred while creating comment");
                return StatusCode(500, "An error occurred while creating the comment");
            }
        }

        [HttpPut("{commentId}")]
        [Authorize]
        public async Task<IActionResult> UpdateComment(Guid commentId, [FromBody] UpdateCommentDto updateCommentDto)
        {
            try
            {
                _logger.LogInformation("[UpdateComment] Start. CommentId: {CommentId}, Request body: {RequestBody}", 
                    commentId, JsonSerializer.Serialize(updateCommentDto));


            var accountId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            _logger.LogInformation("[UpdateComment] AccountId from token: {AccountId}", accountId);
            if (string.IsNullOrEmpty(accountId))
            {
                _logger.LogWarning("[UpdateComment] Unauthorized: Missing accountId in token");
                return Unauthorized();
            }
            var user = await _eventService.GetUserByAccountId(accountId);
            if (user == null)
            {
                _logger.LogWarning("[UpdateComment] User not found for accountId {AccountId}", accountId);
                return Unauthorized();
            }
            var userId = user.UserId.ToString();
            var result = await _eventService.UpdateCommentAsync(commentId, updateCommentDto, accountId, User.IsInRole("Admin"));
            _logger.LogInformation("[UpdateComment] Service result: {Result}", JsonSerializer.Serialize(result));

                if (result.Flag)
                {
                    await _commentHubContext.Clients.All.SendAsync("OnCommentUpdated", result.Data);
                }
                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[UpdateComment] Error occurred while updating comment");
                return StatusCode(500, "An error occurred while updating the comment");
            }
        }

        [HttpDelete("{commentId}")]
        [Authorize]
        public async Task<IActionResult> DeleteComment(Guid commentId)
        {
            try
            {
                _logger.LogInformation("[DeleteComment] Start. CommentId: {CommentId}", commentId);


            var accountId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            _logger.LogInformation("[DeleteComment] AccountId from token: {AccountId}", accountId);
            if (string.IsNullOrEmpty(accountId))
            {
                _logger.LogWarning("[DeleteComment] Unauthorized: Missing accountId in token");
                return Unauthorized();
            }
            var user = await _eventService.GetUserByAccountId(accountId);
            if (user == null)
            {
                _logger.LogWarning("[DeleteComment] User not found for accountId {AccountId}", accountId);
                return Unauthorized();
            }
            var userId = user.UserId.ToString();
            var isAdmin = User.IsInRole("Admin");
            _logger.LogInformation("[DeleteComment] IsAdmin: {IsAdmin}", isAdmin);
            _logger.LogInformation("[DeleteComment] Calling EventService.DeleteCommentAsync");
            var result = await _eventService.DeleteCommentAsync(commentId, accountId, isAdmin);
            _logger.LogInformation("[DeleteComment] Service result: {Result}", JsonSerializer.Serialize(result));

                // Xóa report liên quan đến comment này
                if (result.Flag)
                {
                    await _commentHubContext.Clients.All.SendAsync("OnCommentDeleted", commentId);
                }

                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[DeleteComment] Error occurred while deleting comment");
                return StatusCode(500, "An error occurred while deleting the comment");
            }
        }

        [HttpGet("event/{eventId}")]
        public async Task<IActionResult> GetCommentsByEventId(string eventId)
        {
            try
            {
                _logger.LogInformation("[GetCommentsByEventId] Start. EventId: {EventId}", eventId);
                var result = await _eventService.GetCommentsByEventIdAsync(eventId);
                _logger.LogInformation("[GetCommentsByEventId] Service result: {Result}", JsonSerializer.Serialize(result));
                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[GetCommentsByEventId] Error occurred while getting comments");
                return StatusCode(500, "An error occurred while retrieving comments");
            }
        }

        [HttpGet("{commentId}")]
        public async Task<IActionResult> GetCommentById(Guid commentId)
        {
            try
            {
                _logger.LogInformation("[GetCommentById] Start. CommentId: {CommentId}", commentId);
                var result = await _eventService.GetCommentByIdAsync(commentId);
                _logger.LogInformation("[GetCommentById] Service result: {Result}", JsonSerializer.Serialize(result));
                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[GetCommentById] Error occurred while getting comment");
                return StatusCode(500, "An error occurred while retrieving the comment");
            }
        }

        [HttpGet("user/{userId}")]
        public async Task<IActionResult> GetCommentsByUserId(string userId)
        {
            try
            {
                _logger.LogInformation("[GetCommentsByUserId] Start. UserId: {UserId}", userId);
                var result = await _eventService.GetCommentsByUserIdAsync(userId);
                _logger.LogInformation("[GetCommentsByUserId] Service result: {Result}", JsonSerializer.Serialize(result));
                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[GetCommentsByUserId] Error occurred while getting comments by user");
                return StatusCode(500, "An error occurred while retrieving comments by user");
            }
        }

        [HttpGet("all")]
        public async Task<IActionResult> GetAllComments()
        {
            try
            {
                _logger.LogInformation("[GetAllComments] Start.");
                var result = await _eventService.GetAllCommentsAsync();
                _logger.LogInformation("[GetAllComments] Service result: {Result}", JsonSerializer.Serialize(result));
                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[GetAllComments] Error occurred while getting all comments");
                return StatusCode(500, "An error occurred while retrieving all comments");
            }
        }

        // NEW: Analyze sentiment for event comments (AI service)
        [HttpGet("analyze-sentiment")]
        [Authorize]
        public async Task<ActionResult<ApiResponse<object>>> AnalyzeSentiment(string eventId)
        {
            try
            {
                var subClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(subClaim))
                {
                    return ApiResponse<object>.Fail(401, "Unauthorized: Missing user id in token");
                }
                if (eventId == null)
                {
                    return ApiResponse<object>.Fail(400, "EventId is required");
                }
                var aiServiceUrl = "https://lovely-integral-buck.ngrok-free.app/ai/analyze_sentiment";
                using var httpClient = new HttpClient();
                httpClient.Timeout = TimeSpan.FromSeconds(30);
                var aiRequest = new { event_id = eventId };
                var content = new StringContent(JsonSerializer.Serialize(aiRequest), System.Text.Encoding.UTF8, "application/json");
                var response = await httpClient.PostAsync(aiServiceUrl, content);
                var jsonResponse = await response.Content.ReadAsStringAsync();
                if (response.IsSuccessStatusCode)
                {
                    // Có thể parse về DTO cụ thể nếu biết cấu trúc
                    var resultObj = JsonSerializer.Deserialize<object>(jsonResponse, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                    return Ok(ApiResponse<object>.Success(resultObj));
                }
                else
                {
                    return StatusCode((int)response.StatusCode, ApiResponse<object>.Fail((int)response.StatusCode, $"AI service error: {jsonResponse}"));
                }
            }
            catch (HttpRequestException httpEx)
            {
                return StatusCode(503, ApiResponse<object>.Fail(503, "AI service not responding"));
            }
            catch (JsonException jsonEx)
            {
                return StatusCode(500, ApiResponse<object>.Fail(500, "Error parsing AI service response"));
            }
            catch (Exception ex)
            {
                return StatusCode(500, ApiResponse<object>.Fail(500, "An error occurred while analyzing sentiment"));
            }
        }

        [HttpGet("commentsByPaginate")]
        //[Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponse<PaginatedResponseDto<CommentResponseDto>>>> GetCommentsByPaginate(
            [FromQuery] string? searchTerm,
            [FromQuery] string? eventId,
            [FromQuery] string? userId,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 10,
            [FromQuery] string? sortBy = null,
            [FromQuery] bool sortDescending = true)
        {
            try
            {
                // Create filter DTO
                var filter = new CommentFilterDto
                {
                    SearchTerm = searchTerm,
                    EventId = eventId,
                    UserId = userId,
                    Page = page,
                    PageSize = pageSize,
                    SortBy = sortBy,
                    SortDescending = sortDescending
                };

                var result = await _eventService.GetCommentsWithFilterAsync(filter);
                
                // Send SignalR notification
                await _commentHubContext.Clients.All.SendAsync("OnCommentListFetched", new { 
                    totalItems = result.Data?.TotalItems ?? 0,
                    currentPage = result.Data?.CurrentPage ?? 1
                });
                
                return Ok(result);
            }
            catch (Exception ex)
            {
                return StatusCode(500, ApiResponse<PaginatedResponseDto<CommentResponseDto>>.Fail(500, $"An error occurred while retrieving filtered comments: {ex.Message}"));
            }
        }

        [HttpGet("commentsByEventPaginate")]
        //[Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponse<PaginatedResponseDto<CommentResponseDto>>>> GetCommentsByEventPaginate([FromQuery] PaginationRequestDto pagination, Guid eventId)
        {
            var result = await _eventService.GetCommentsByEventPaginateAsync(eventId, pagination);
            return Ok(result);
        }
    }
} 