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

namespace EventService.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class NewsController : ControllerBase
    {
        private readonly INewsService _newsService;
        private readonly IStorageService _storageService;

        public NewsController(INewsService newsService, IStorageService storageService)
        {
            _newsService = newsService;
            _storageService = storageService;
        }

        [HttpPost]
        [Authorize(Roles = "Admin,EventManager")]
        public async Task<ActionResult<ApiResponse<NewsResponseDto>>> CreateNews(CreateNewsDto createNewsDto)
        {
            var result = await _newsService.CreateNewsAsync(createNewsDto);
            return Ok(result);
        }

        [HttpGet("all")]
        public async Task<ActionResult<ApiResponse<PaginatedResponseDto<NewsResponseDto>>>> GetAllNews([FromQuery] PaginationRequestDto pagination)
        {
            var result = await _newsService.GetAllNewsAsync(pagination);
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        [HttpGet("all-Home")]
        public async Task<ActionResult<ApiResponse<PaginatedResponseDto<NewsResponseDto>>>> GetAllNewsHome([FromQuery] PaginationRequestDto pagination)
        {
            var result = await _newsService.GetAllNewsHomeAsync(pagination);
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        [HttpGet("active")]
        public async Task<ActionResult<ApiResponse<PaginatedResponseDto<NewsResponseDto>>>> GetAllActiveNews([FromQuery] PaginationRequestDto pagination)
        {
            var result = await _newsService.GetAllNewsActiveAsync(pagination);
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        [HttpGet("inactive")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponse<PaginatedResponseDto<NewsResponseDto>>>> GetAllInactiveNews([FromQuery] PaginationRequestDto pagination)
        {
            var result = await _newsService.GetAllNewsInactiveAsync(pagination);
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
            var result = await _newsService.UpdateNewsAsync(newsId, newsDto);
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
                var success = await _storageService.DeleteImageAsync(imageUrl);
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

        [HttpPost("{newsId}/report")]
        [Authorize]
        public async Task<IActionResult> ReportNews(Guid newsId, [FromBody] ReportNewsDto reportDto)
        {
            try
            {
                Console.WriteLine($"[ReportNews] Start. newsId: {newsId}, reportDto: {JsonSerializer.Serialize(reportDto)}");
                
                var reporterId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                Console.WriteLine($"[ReportNews] ReporterId from token: {reporterId}");
                
                if (string.IsNullOrEmpty(reporterId))
                {
                    Console.WriteLine("[ReportNews] Unauthorized: Missing reporterId in token");
                    return Unauthorized();
                }

                Console.WriteLine("[ReportNews] Calling NewsService.ReportNewsAsync");
                var result = await _newsService.ReportNewsAsync(newsId, reportDto, reporterId);
                Console.WriteLine($"[ReportNews] Service result: {JsonSerializer.Serialize(result)}");

                if (!result.Flag)
                {
                    Console.WriteLine($"[ReportNews] Bad request: {result.Message}");
                    return BadRequest(result);
                }

                Console.WriteLine("[ReportNews] Success");
                return Ok(result);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ReportNews] Exception: {ex}");
                return StatusCode(500, new { message = "Internal server error", error = ex.Message });
            }
        }

        [HttpGet("{newsId}/reports")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetNewsReports(string newsId)
        {
            var result = await _newsService.GetNewsReportsByNewsIdAsync(newsId);
            return Ok(result);
        }

        [HttpGet("reports/my-reports")]
        [Authorize]
        public async Task<IActionResult> GetMyReports()
        {
            var reporterId = User.FindFirst("sub")?.Value;
            if (string.IsNullOrEmpty(reporterId))
            {
                return Unauthorized();
            }

            var result = await _newsService.GetNewsReportsByReporterIdAsync(reporterId);
            return Ok(result);
        }

        [HttpGet("reports")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetAllReports()
        {
            var result = await _newsService.GetAllNewsReportsAsync();
            return Ok(result);
        }

        [HttpPut("reports/{reportId}/status")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> UpdateReportStatus(Guid reportId, [FromBody] ReportStatus status)
        {
            var result = await _newsService.UpdateNewsReportStatusAsync(reportId, status);
            if (!result.Flag)
            {
                return BadRequest(result);
            }

            return Ok(result);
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
    }
} 