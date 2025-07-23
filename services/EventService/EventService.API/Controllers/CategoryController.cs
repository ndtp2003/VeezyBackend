using EventService.Application.DTOs.Requests;
using EventService.Application.DTOs.Responses;
using EventService.Application.Common;
using EventService.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using SharedPref.Hubs;
using EventService.Infrastructure.Services;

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
        public async Task<ActionResult<ApiResponse<PaginatedResponseDto<CategoryResponseDto>>>> GetCategoriesByPaginateAsync([FromQuery] PaginationRequestDto pagination)
        {
            var result = await _categoryService.GetCategoriesByPaginateAsync(pagination);
            return Ok(result);
        }
    }
} 