using Data.Mongo.Entities;
using EventService.Application.DTOs.Requests;
using EventService.Application.Common;

namespace EventService.Application.Interfaces
{
    public interface ICategoryRepository
    {
        Task<Category> CreateCategoryAsync(Category category);
        Task<Category?> GetCategoryByIdAsync(Guid categoryId);
        Task<List<Category>> GetAllCategoriesAsync();
        Task<Category> UpdateCategoryAsync(Category category);
        Task<bool> DeleteCategoryAsync(Guid categoryId);
        Task<bool> IsCategoryUsedInEventsAsync(Guid categoryId);
        Task<bool> IsCategoryNameExistsAsync(string categoryName, Guid? excludeCategoryId = null);
        
        // New method with filtering
        Task<PaginatedResponseDto<Category>> GetCategoriesWithFilterAsync(CategoryFilterDto filter);
    }
} 