using EventService.Application.DTOs;

namespace EventService.Application.Interfaces
{
    public interface ICategoryService
    {
        Task<CategoryResponseDto> CreateCategoryAsync(CategoryDto categoryDto);
        Task<CategoryResponseDto> GetCategoryByIdAsync(Guid categoryId);
        Task<List<CategoryResponseDto>> GetAllCategoriesAsync();
        Task<CategoryResponseDto> UpdateCategoryAsync(Guid categoryId, CategoryDto categoryDto);
        Task<bool> DeleteCategoryAsync(Guid categoryId);
    }
} 