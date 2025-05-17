using EventService.Application.DTOs;

namespace EventService.Application.Interfaces
{
    public interface ICategoryService
    {
        Task<ApiResponse<CategoryResponseDto>> CreateCategoryAsync(CategoryDto categoryDto);
        Task<ApiResponse<CategoryResponseDto>> GetCategoryByIdAsync(Guid categoryId);
        Task<ApiResponse<List<CategoryResponseDto>>> GetAllCategoriesAsync();
        Task<ApiResponse<CategoryResponseDto>> UpdateCategoryAsync(Guid categoryId, CategoryDto categoryDto);
        Task<ApiResponse<bool>> DeleteCategoryAsync(Guid categoryId);
    }
} 