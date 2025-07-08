using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using EventService.Application.DTOs.Requests;
using EventService.Application.Interfaces;
using System.Security.Claims;
using System.Text.Json;
using System.Net.Http;
using Microsoft.AspNetCore.SignalR;
using SharedPref.Hubs;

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

                _logger.LogInformation("[CreateComment] Calling EventService.CreateCommentAsync");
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

                _logger.LogInformation("[UpdateComment] Calling EventService.UpdateCommentAsync");
                var isAdmin = User.IsInRole("Admin");
                var result = await _eventService.UpdateCommentAsync(commentId, updateCommentDto, accountId, isAdmin);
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
    }
} 