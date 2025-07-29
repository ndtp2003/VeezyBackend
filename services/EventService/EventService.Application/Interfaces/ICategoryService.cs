using EventService.Application.DTOs.Requests;
using EventService.Application.DTOs.Responses;
using EventService.Application.Common;

namespace EventService.Application.Interfaces
{
    public interface ICategoryService
    {
        Task<ApiResponse<CategoryResponseDto>> CreateCategoryAsync(CategoryDto categoryDto);
        Task<ApiResponse<CategoryResponseDto>> GetCategoryByIdAsync(Guid categoryId);
        Task<ApiResponse<List<CategoryResponseDto>>> GetAllCategoriesAsync();
        Task<ApiResponse<CategoryResponseDto>> UpdateCategoryAsync(Guid categoryId, CategoryDto categoryDto);
        Task<ApiResponse<bool>> DeleteCategoryAsync(Guid categoryId);
        Task<ApiResponse<PaginatedResponseDto<CategoryResponseDto>>> GetCategoriesByPaginateAsync(PaginationRequestDto pagination);
        
        // New method with filtering
        Task<ApiResponse<PaginatedResponseDto<CategoryResponseDto>>> GetCategoriesWithFilterAsync(CategoryFilterDto filter);
    }
} 