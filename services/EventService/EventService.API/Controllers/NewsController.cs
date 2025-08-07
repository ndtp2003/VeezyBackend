using EventService.Application.DTOs.Requests;
using EventService.Application.DTOs.Responses;
using EventService.Application.Common;
using EventService.Application.Interfaces;
using EventService.Domain.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Data.Mongo.Entities;
using EventService.Infrastructure.Services;
using System.Text.Json;
using NotificationService.Application.Interfaces;
using System.Net.Http;
using SharedPref.Enums;
using Microsoft.AspNetCore.SignalR;
using SharedPref.Hubs;
using System.Web;

namespace EventService.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class NewsController : ControllerBase
    {
        private readonly INewsService _newsService;
        private readonly IStorageService _storageService;
        private readonly HttpClient _httpClient;
        private readonly IHubContext<NewsHub> _newsHubContext;

        public NewsController(INewsService newsService, IStorageService storageService, HttpClient httpClient, IHubContext<NewsHub> newsHubContext)
        {
            _newsService = newsService;
            _storageService = storageService;
            _httpClient = httpClient;
            _newsHubContext = newsHubContext;
        }

        [HttpPost]
        [Authorize(Roles = "Admin,EventManager")]
        public async Task<ActionResult<ApiResponse<NewsResponseDto>>> CreateNews(CreateNewsDto createNewsDto)
        {
            var accountId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(accountId))
            {
                return Unauthorized(new ApiResponse<string> { Flag = false, Code = 401, Message = "User not authenticated." });
            }
            var user = await _newsService.GetUserByAccountId(accountId);
            if (user == null)
            {
                return Unauthorized(new ApiResponse<string> { Flag = false, Code = 401, Message = "User not found." });
            }
            createNewsDto.AuthorId = user.UserId.ToString();
            // Nếu là Admin thì tự động duyệt
            if (User.IsInRole("Admin"))
            {
                createNewsDto.IsApprove = Data.Mongo.Entities.NewsStatus.Approved;
            }
            var result = await _newsService.CreateNewsAsync(createNewsDto);
            if (result.Flag)
            {
                await _newsHubContext.Clients.All.SendAsync("OnNewsCreated", result.Data);
            }
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        [HttpGet("all")]
        public async Task<ActionResult<ApiResponse<PaginatedResponseDto<NewsResponseDto>>>> GetAllNews(
            [FromQuery] PaginationRequestDto pagination,
            [FromQuery] string? searchTerm = null,
            [FromQuery] string? authorFullName = null,
            [FromQuery] string? eventId = null,
            [FromQuery] string? authorId = null,
            [FromQuery] string? sortBy = "CreatedAt",
            [FromQuery] bool sortDescending = true)
        {
            // URL decode parameters
            if (!string.IsNullOrEmpty(searchTerm))
            {
                searchTerm = HttpUtility.UrlDecode(searchTerm);
            }
            
            if (!string.IsNullOrEmpty(authorFullName))
            {
                authorFullName = HttpUtility.UrlDecode(authorFullName);
            }

            var filter = new NewsFilterDto
            {
                SearchTerm = searchTerm,
                AuthorFullName = authorFullName,
                EventId = eventId,
                AuthorId = authorId,
                SortBy = sortBy,
                SortDescending = sortDescending
            };

            var result = await _newsService.GetAllNewsAsync(pagination, filter);
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        [HttpGet("all-Home")]
        public async Task<ActionResult<ApiResponse<PaginatedResponseDto<NewsResponseDto>>>> GetAllNewsHome(
            [FromQuery] PaginationRequestDto pagination,
            [FromQuery] string? searchTerm = null,
            [FromQuery] string? authorFullName = null,
            [FromQuery] string? eventId = null,
            [FromQuery] string? authorId = null,
            [FromQuery] string? sortBy = "CreatedAt",
            [FromQuery] bool sortDescending = true)
        {
            // URL decode parameters
            if (!string.IsNullOrEmpty(searchTerm))
            {
                searchTerm = HttpUtility.UrlDecode(searchTerm);
            }
            
            if (!string.IsNullOrEmpty(authorFullName))
            {
                authorFullName = HttpUtility.UrlDecode(authorFullName);
            }

            var filter = new NewsFilterDto
            {
                SearchTerm = searchTerm,
                AuthorFullName = authorFullName,
                EventId = eventId,
                AuthorId = authorId,
                SortBy = sortBy,
                SortDescending = sortDescending
            };

            var result = await _newsService.GetAllNewsHomeAsync(pagination, filter);
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        [HttpGet("approve")]
        public async Task<ActionResult<ApiResponse<PaginatedResponseDto<NewsResponseDto>>>> GetAllActiveNews(
            [FromQuery] PaginationRequestDto pagination,
            [FromQuery] string? searchTerm = null,
            [FromQuery] string? authorFullName = null,
            [FromQuery] string? eventId = null,
            [FromQuery] string? authorId = null,
            [FromQuery] string? sortBy = "CreatedAt",
            [FromQuery] bool sortDescending = true)
        {
            // URL decode parameters
            if (!string.IsNullOrEmpty(searchTerm))
            {
                searchTerm = HttpUtility.UrlDecode(searchTerm);
            }
            
            if (!string.IsNullOrEmpty(authorFullName))
            {
                authorFullName = HttpUtility.UrlDecode(authorFullName);
            }

            var filter = new NewsFilterDto
            {
                SearchTerm = searchTerm,
                AuthorFullName = authorFullName,
                EventId = eventId,
                AuthorId = authorId,
                SortBy = sortBy,
                SortDescending = sortDescending
            };

            var result = await _newsService.GetAllNewsActiveAsync(pagination, filter);
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        [HttpGet("approved")]
        public async Task<ActionResult<ApiResponse<PaginatedResponseDto<NewsResponseDto>>>> GetAllApprovedNews(
            [FromQuery] PaginationRequestDto pagination,
            [FromQuery] string? searchTerm = null,
            [FromQuery] string? authorFullName = null,
            [FromQuery] string? eventId = null,
            [FromQuery] string? authorId = null,
            [FromQuery] string? sortBy = "CreatedAt",
            [FromQuery] bool sortDescending = true)
        {
            // URL decode parameters
            if (!string.IsNullOrEmpty(searchTerm))
            {
                searchTerm = HttpUtility.UrlDecode(searchTerm);
            }
            
            if (!string.IsNullOrEmpty(authorFullName))
            {
                authorFullName = HttpUtility.UrlDecode(authorFullName);
            }

            var filter = new NewsFilterDto
            {
                SearchTerm = searchTerm,
                AuthorFullName = authorFullName,
                EventId = eventId,
                AuthorId = authorId,
                SortBy = sortBy,
                SortDescending = sortDescending
            };

            var result = await _newsService.GetAllApprovedNewsAsync(pagination, filter);
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        [HttpGet("pending")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponse<PaginatedResponseDto<NewsResponseDto>>>> GetPendingNews(
            [FromQuery] PaginationRequestDto pagination,
            [FromQuery] string? searchTerm = null,
            [FromQuery] string? authorFullName = null,
            [FromQuery] string? eventId = null,
            [FromQuery] string? authorId = null,
            [FromQuery] string? sortBy = "CreatedAt",
            [FromQuery] bool sortDescending = true)
        {
            // URL decode parameters
            if (!string.IsNullOrEmpty(searchTerm))
            {
                searchTerm = HttpUtility.UrlDecode(searchTerm);
            }
            
            if (!string.IsNullOrEmpty(authorFullName))
            {
                authorFullName = HttpUtility.UrlDecode(authorFullName);
            }

            var filter = new NewsFilterDto
            {
                SearchTerm = searchTerm,
                AuthorFullName = authorFullName,
                EventId = eventId,
                AuthorId = authorId,
                SortBy = sortBy,
                SortDescending = sortDescending
            };

            var result = await _newsService.GetPendingNewsAsync(pagination, filter);
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        [HttpGet("rejected")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponse<PaginatedResponseDto<NewsResponseDto>>>> GetRejectedNews(
            [FromQuery] PaginationRequestDto pagination,
            [FromQuery] string? searchTerm = null,
            [FromQuery] string? authorFullName = null,
            [FromQuery] string? eventId = null,
            [FromQuery] string? authorId = null,
            [FromQuery] string? sortBy = "CreatedAt",
            [FromQuery] bool sortDescending = true)
        {
            // URL decode parameters
            if (!string.IsNullOrEmpty(searchTerm))
            {
                searchTerm = HttpUtility.UrlDecode(searchTerm);
            }
            
            if (!string.IsNullOrEmpty(authorFullName))
            {
                authorFullName = HttpUtility.UrlDecode(authorFullName);
            }

            var filter = new NewsFilterDto
            {
                SearchTerm = searchTerm,
                AuthorFullName = authorFullName,
                EventId = eventId,
                AuthorId = authorId,
                SortBy = sortBy,
                SortDescending = sortDescending
            };

            var result = await _newsService.GetRejectedNewsAsync(pagination, filter);
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        [HttpGet("my-news")]
        [Authorize(Roles = "Admin,EventManager")]
        public async Task<ActionResult<ApiResponse<PaginatedResponseDto<NewsResponseDto>>>> GetMyNews(
            [FromQuery] PaginationRequestDto pagination,
            [FromQuery] string? searchTerm = null,
            [FromQuery] string? eventId = null,
            [FromQuery] string? sortBy = "CreatedAt",
            [FromQuery] bool sortDescending = true)
        {
            var accountId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(accountId))
            {
                return Unauthorized(new ApiResponse<string> { Flag = false, Code = 401, Message = "User not authenticated." });
            }
            var user = await _newsService.GetUserByAccountId(accountId);
            if (user == null)
            {
                return Unauthorized(new ApiResponse<string> { Flag = false, Code = 401, Message = "User not found." });
            }
            var userId = user.UserId.ToString();
            
            // URL decode parameters
            if (!string.IsNullOrEmpty(searchTerm))
            {
                searchTerm = HttpUtility.UrlDecode(searchTerm);
            }

            var filter = new NewsFilterDto
            {
                SearchTerm = searchTerm,
                EventId = eventId,
                SortBy = sortBy,
                SortDescending = sortDescending
            };

            var result = await _newsService.GetMyNewsAsync(pagination, userId, filter);
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        [HttpGet("byEvent")]
        [Authorize(Roles = "Admin,EventManager")]
        public async Task<ActionResult<ApiResponse<PaginatedResponseDto<NewsResponseDto>>>> GetNewsByEventAsync(string eventId, [FromQuery] PaginationRequestDto pagination)
        {
            var result = await _newsService.GetNewsByEventAsync(pagination, eventId);
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        [HttpGet("byAuthorPublic")]
        public async Task<ActionResult<ApiResponse<PaginatedResponseDto<NewsResponseDto>>>> GetNewsByAuthorPublicAsync(string authorId, [FromQuery] PaginationRequestDto pagination)
        {
            var result = await _newsService.GetNewsByAuthorPublicAsync(pagination, authorId);
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        [HttpGet("byAuthor")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponse<PaginatedResponseDto<NewsResponseDto>>>> GetNewsByAuthorAsync(string authorId, [FromQuery] PaginationRequestDto pagination)
        {
            var result = await _newsService.GetNewsByAuthorAsync(pagination, authorId);
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        [HttpGet("{newsId}")]
        public async Task<ActionResult<ApiResponse<NewsResponseDto>>> GetNewsById(Guid newsId)
        {
            var result = await _newsService.GetNewsByIdAsync(newsId);
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        [HttpPut("{newsId}")]
        [Authorize(Roles = "Admin,EventManager")]
        public async Task<ActionResult<ApiResponse<NewsResponseDto>>> UpdateNews(Guid newsId, UpdateNewsDto newsDto)
        {
            var accountId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(accountId))
            {
                return Unauthorized(new ApiResponse<string> { Flag = false, Code = 401, Message = "User not authenticated." });
            }
            var user = await _newsService.GetUserByAccountId(accountId);
            if (user == null)
            {
                return Unauthorized(new ApiResponse<string> { Flag = false, Code = 401, Message = "User not found." });
            }
            newsDto.AuthorId = user.UserId.ToString();
            var result = await _newsService.UpdateNewsAsync(newsId, newsDto);
            if (result.Flag)
            {
                await _newsHubContext.Clients.All.SendAsync("OnNewsUpdated", result.Data);
            }
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        [HttpDelete("{newsId}")]
        [Authorize(Roles = "Admin,EventManager")]
        public async Task<ActionResult<ApiResponse<bool>>> DeleteNews(Guid newsId)
        {  
            var result = await _newsService.DeleteNewsAsync(newsId);
            
            if (result.Flag)
            {
                await _newsService.DeleteReportsByTargetIdAndTypeAsync(newsId.ToString(), Data.Mongo.Entities.ReportTargetType.News);
                await _newsHubContext.Clients.All.SendAsync("OnNewsDeleted", newsId);
            }
            
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        [HttpPost("upload-image")]
        //[Authorize(Roles = "Admin,EventManager")]
        public async Task<ActionResult<ApiResponse<string>>> UploadImage(IFormFile file)
        {
            try
            {
                if (file == null || file.Length == 0)
                {
                    return BadRequest(ApiResponse<string>.Fail(400, "No file was uploaded"));
                }

                var extension = Path.GetExtension(file.FileName).ToLower();
                if (!new[] { ".jpg", ".jpeg", ".png", ".gif" }.Contains(extension))
                {
                    return BadRequest(ApiResponse<string>.Fail(400, "Invalid file format. Only jpg, jpeg, png, and gif are allowed."));
                }

                using var memoryStream = new MemoryStream();
                await file.CopyToAsync(memoryStream);
                var fileBytes = memoryStream.ToArray();

                var base64String = Convert.ToBase64String(fileBytes);
                var mimeType = file.ContentType;
                var base64FileData = $"data:{mimeType};base64,{base64String}";

                var fileName = $"{Guid.NewGuid()}{extension}";
                var imageUrl = await _storageService.UploadNewsImageAsync(base64FileData, fileName);

                return Ok(ApiResponse<string>.Success(imageUrl));
            }
            catch (Exception ex)
            {
                return StatusCode(500, ApiResponse<string>.Fail(500, "An error occurred while uploading the file"));
            }
        }

        [HttpDelete("delete-image")]
        [Authorize(Roles = "Admin,EventManager")]
        public async Task<ActionResult<ApiResponse<bool>>> DeleteImage([FromQuery] string imageUrl)
        {
            try
            {
                var success = await _storageService.DeleteNewsImageAsync(imageUrl);
                if (success)
                {
                    return Ok(ApiResponse<bool>.Success(true));
                }
                return NotFound(ApiResponse<bool>.Fail(404, "Image not found"));
            }
            catch (Exception ex)
            {
                return StatusCode(500, ApiResponse<bool>.Fail(500, "An error occurred while deleting the image"));
            }
        }

        [HttpGet("followed")]
        [Authorize]
        public async Task<ActionResult<ApiResponse<PaginatedResponseDto<NewsResponseDto>>>> GetNewsFromFollowedEventManagers([FromQuery] PaginationRequestDto pagination)
        {
            var userId = User.FindFirst("sub")?.Value;
            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized();
            }

            var result = await _newsService.GetNewsFromFollowedEventManagersAsync(pagination, userId);
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        [HttpPut("{newsId}/approve")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponse<NewsResponseDto>>> ApproveNews(Guid newsId)
        {
            var result = await _newsService.ApproveNewsAsync(newsId);
            if (result.Flag)
            {
                await _newsHubContext.Clients.All.SendAsync("OnNewsApproved", result.Data);
            }
            return Ok(result);
        }

        public class RejectNewsDto
        {
            public string Reason { get; set; } = null!;
        }

        [HttpPut("{newsId}/reject")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponse<NewsResponseDto>>> RejectNews(Guid newsId, [FromBody] RejectNewsDto dto)
        {
            var result = await _newsService.RejectNewsAsync(newsId, dto.Reason);
            if (result.Flag)
            {
                await _newsHubContext.Clients.All.SendAsync("OnNewsRejected", result.Data);
            }
            return Ok(result);
        }

        [HttpPost("migrate-status")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponse<bool>>> MigrateNewsStatus()
        {
            var result = await _newsService.MigrateNewsStatusToIsApproveAsync();
            return Ok(result);
        }

        [HttpPut("{newsId}/hide")]
        [Authorize(Roles = "Admin,EventManager")]
        public async Task<ActionResult<ApiResponse<NewsResponseDto>>> HideNews(Guid newsId)
        {
            var result = await _newsService.UpdateNewsStatusAsync(newsId, false);
            if (result.Flag)
            {
                await _newsHubContext.Clients.All.SendAsync("OnNewsHidden", newsId);
            }
            return Ok(result);
        }

        [HttpPut("{newsId}/show")]
        [Authorize(Roles = "Admin,EventManager")]
        public async Task<ActionResult<ApiResponse<NewsResponseDto>>> ShowNews(Guid newsId)
        {
            var result = await _newsService.UpdateNewsStatusAsync(newsId, true);
            if (result.Flag)
            {
                await _newsHubContext.Clients.All.SendAsync("OnNewsUnhidden", newsId);
            }
            return Ok(result);
        }
    }
} 