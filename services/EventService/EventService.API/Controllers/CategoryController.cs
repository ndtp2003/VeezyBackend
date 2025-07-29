using EventService.Application.DTOs.Requests;
using EventService.Application.DTOs.Responses;
using EventService.Application.Common;
using EventService.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using SharedPref.Hubs;
using EventService.Infrastructure.Services;
using System.Web;

namespace EventService.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class CategoryController : ControllerBase
    {
        private readonly ICategoryService _categoryService;
        private readonly IHubContext<NotificationHub> _hubContext;

        public CategoryController(ICategoryService categoryService, IHubContext<NotificationHub> hubContext)
        {
            _categoryService = categoryService;
            _hubContext = hubContext;
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponse<CategoryResponseDto>>> CreateCategory(CategoryDto categoryDto)
        {
            var result = await _categoryService.CreateCategoryAsync(categoryDto);
            if (result.Flag)
            {
                await _hubContext.Clients.All.SendAsync("OnCategoryCreated", result.Data);
            }
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        [HttpGet("{categoryId}")]
        public async Task<ActionResult<ApiResponse<CategoryResponseDto>>> GetCategory(Guid categoryId)
        {
            var result = await _categoryService.GetCategoryByIdAsync(categoryId);
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        [HttpGet]
        public async Task<ActionResult<ApiResponse<List<CategoryResponseDto>>>> GetAllCategories()
        {
            var result = await _categoryService.GetAllCategoriesAsync();
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        [HttpPut("{categoryId}")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponse<CategoryResponseDto>>> UpdateCategory(Guid categoryId, CategoryDto categoryDto)
        {
            var result = await _categoryService.UpdateCategoryAsync(categoryId, categoryDto);
            if (result.Flag)
            {
                await _hubContext.Clients.All.SendAsync("OnCategoryUpdated", result.Data);
            }
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        [HttpDelete("{categoryId}")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponse<bool>>> DeleteCategory(Guid categoryId)
        {
            var result = await _categoryService.DeleteCategoryAsync(categoryId);
            if (result.Flag)
            {
                await _hubContext.Clients.All.SendAsync("OnCategoryDeleted", categoryId);
            }
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        [HttpGet("getCategoriesByPaginate")]
        //[Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponse<PaginatedResponseDto<CategoryResponseDto>>>> GetCategoriesByPaginateAsync(
            [FromQuery] string? searchTerm = null,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 10,
            [FromQuery] string? sortBy = null,
            [FromQuery] bool sortDescending = false)
        {
            // URL decode search term
            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                searchTerm = HttpUtility.UrlDecode(searchTerm);
            }

            var filter = new CategoryFilterDto
            {
                SearchTerm = searchTerm,
                Page = page,
                PageSize = pageSize,
                SortBy = sortBy,
                SortDescending = sortDescending
            };

            var result = await _categoryService.GetCategoriesWithFilterAsync(filter);
            if (result.Flag)
            {
                await _hubContext.Clients.All.SendAsync("CategoryListFetched", result.Data);
            }
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }
    }
} 