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

namespace EventService.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class NewsController : ControllerBase
    {
        private readonly INewsService _newsService;

        public NewsController(INewsService newsService)
        {
            _newsService = newsService;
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
        [Authorize(Roles = "Admin")]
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
    }
} 