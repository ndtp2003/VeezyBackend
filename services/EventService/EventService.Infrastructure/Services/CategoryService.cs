using Data.Mongo.Entities;
using EventService.Application.DTOs;
using EventService.Application.Interfaces;

namespace EventService.Infrastructure.Services
{
    public class CategoryService : ICategoryService
    {
        private readonly ICategoryRepository _categoryRepository;

        public CategoryService(ICategoryRepository categoryRepository)
        {
            _categoryRepository = categoryRepository;
        }

        public async Task<CategoryResponseDto> CreateCategoryAsync(CategoryDto categoryDto)
        {
            if (await _categoryRepository.IsCategoryNameExistsAsync(categoryDto.CategoryName))
            {
                throw new InvalidOperationException($"Category with name '{categoryDto.CategoryName}' already exists.");
            }

            var category = new Category
            {
                CategoryId = Guid.NewGuid(),
                CategoryName = categoryDto.CategoryName,
                CategoryDescription = categoryDto.CategoryDescription
            };

            var result = await _categoryRepository.CreateCategoryAsync(category);
            return MapToResponseDto(result);
        }

        public async Task<CategoryResponseDto> GetCategoryByIdAsync(Guid categoryId)
        {
            var category = await _categoryRepository.GetCategoryByIdAsync(categoryId);
            if (category == null)
                throw new KeyNotFoundException($"Category with ID {categoryId} not found.");

            return MapToResponseDto(category);
        }

        public async Task<List<CategoryResponseDto>> GetAllCategoriesAsync()
        {
            var categories = await _categoryRepository.GetAllCategoriesAsync();
            return categories.Select(MapToResponseDto).ToList();
        }

        public async Task<CategoryResponseDto> UpdateCategoryAsync(Guid categoryId, CategoryDto categoryDto)
        {
            var existingCategory = await _categoryRepository.GetCategoryByIdAsync(categoryId);
            if (existingCategory == null)
                throw new KeyNotFoundException($"Category with ID {categoryId} not found.");

            if (await _categoryRepository.IsCategoryNameExistsAsync(categoryDto.CategoryName, categoryId))
            {
                throw new InvalidOperationException($"Category with name '{categoryDto.CategoryName}' already exists.");
            }

            existingCategory.CategoryName = categoryDto.CategoryName;
            existingCategory.CategoryDescription = categoryDto.CategoryDescription;

            var result = await _categoryRepository.UpdateCategoryAsync(existingCategory);
            return MapToResponseDto(result);
        }

        public async Task<bool> DeleteCategoryAsync(Guid categoryId)
        {
            var isUsed = await _categoryRepository.IsCategoryUsedInEventsAsync(categoryId);
            if (isUsed)
                throw new InvalidOperationException("Cannot delete category as it is being used in events.");

            return await _categoryRepository.DeleteCategoryAsync(categoryId);
        }

        private static CategoryResponseDto MapToResponseDto(Category category)
        {
            return new CategoryResponseDto
            {
                CategoryId = category.CategoryId,
                CategoryName = category.CategoryName,
                CategoryDescription = category.CategoryDescription
            };
        }
    }
} 