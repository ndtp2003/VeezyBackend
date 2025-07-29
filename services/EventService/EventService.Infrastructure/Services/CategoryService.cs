using Data.Mongo.Entities;
using EventService.Application.DTOs.Requests;
using EventService.Application.DTOs.Responses;
using EventService.Application.Common;
using EventService.Application.Interfaces;
using EventService.Application.Mappings;

namespace EventService.Infrastructure.Services
{
    public class CategoryService : ICategoryService
    {
        private readonly ICategoryRepository _categoryRepository;

        public CategoryService(ICategoryRepository categoryRepository)
        {
            _categoryRepository = categoryRepository;
        }

        public async Task<ApiResponse<CategoryResponseDto>> CreateCategoryAsync(CategoryDto categoryDto)
        {
            try
            {
                if (await _categoryRepository.IsCategoryNameExistsAsync(categoryDto.CategoryName))
                {
                    return ApiResponse<CategoryResponseDto>.Fail(400, $"Category with name '{categoryDto.CategoryName}' already exists.");
                }

                var category = new Category
                {
                    CategoryId = Guid.NewGuid(),
                    CategoryName = categoryDto.CategoryName,
                    CategoryDescription = categoryDto.CategoryDescription
                };

                var result = await _categoryRepository.CreateCategoryAsync(category);
                return ApiResponse<CategoryResponseDto>.Success(EventMappingProfile.MapToResponseDto(result));
            }
            catch (Exception ex)
            {
                return ApiResponse<CategoryResponseDto>.Fail(500, "An error occurred while creating the category.");
            }
        }

        public async Task<ApiResponse<CategoryResponseDto>> GetCategoryByIdAsync(Guid categoryId)
        {
            try
            {
                var category = await _categoryRepository.GetCategoryByIdAsync(categoryId);
                if (category == null)
                    return ApiResponse<CategoryResponseDto>.Fail(404, $"Category with ID {categoryId} not found.");

                return ApiResponse<CategoryResponseDto>.Success(EventMappingProfile.MapToResponseDto(category));
            }
            catch (Exception ex)
            {
                return ApiResponse<CategoryResponseDto>.Fail(500, "An error occurred while retrieving the category.");
            }
        }

        public async Task<ApiResponse<List<CategoryResponseDto>>> GetAllCategoriesAsync()
        {
            try
            {
                var categories = await _categoryRepository.GetAllCategoriesAsync();
                var categoryDtos = categories.Select(EventMappingProfile.MapToResponseDto).ToList();
                return ApiResponse<List<CategoryResponseDto>>.Success(categoryDtos);
            }
            catch (Exception ex)
            {
                return ApiResponse<List<CategoryResponseDto>>.Fail(500, "An error occurred while retrieving categories.");
            }
        }

        public async Task<ApiResponse<CategoryResponseDto>> UpdateCategoryAsync(Guid categoryId, CategoryDto categoryDto)
        {
            try
            {
                var existingCategory = await _categoryRepository.GetCategoryByIdAsync(categoryId);
                if (existingCategory == null)
                    return ApiResponse<CategoryResponseDto>.Fail(404, $"Category with ID {categoryId} not found.");

                if (await _categoryRepository.IsCategoryNameExistsAsync(categoryDto.CategoryName, categoryId))
                {
                    return ApiResponse<CategoryResponseDto>.Fail(400, $"Category with name '{categoryDto.CategoryName}' already exists.");
                }

                existingCategory.CategoryName = categoryDto.CategoryName;
                existingCategory.CategoryDescription = categoryDto.CategoryDescription;

                var result = await _categoryRepository.UpdateCategoryAsync(existingCategory);
                return ApiResponse<CategoryResponseDto>.Success(EventMappingProfile.MapToResponseDto(result));
            }
            catch (Exception ex)
            {
                return ApiResponse<CategoryResponseDto>.Fail(500, "An error occurred while updating the category.");
            }
        }

        public async Task<ApiResponse<bool>> DeleteCategoryAsync(Guid categoryId)
        {
            try
            {
                var isUsed = await _categoryRepository.IsCategoryUsedInEventsAsync(categoryId);
                if (isUsed)
                    return ApiResponse<bool>.Fail(400, "Cannot delete category as it is being used in events.");

                var result = await _categoryRepository.DeleteCategoryAsync(categoryId);
                return result
                    ? ApiResponse<bool>.Success(true)
                    : ApiResponse<bool>.Fail(404, $"Category with ID {categoryId} not found.");
            }
            catch (Exception ex)
            {
                return ApiResponse<bool>.Fail(500, "An error occurred while deleting the category.");
            }
        }

        private PaginatedResponseDto<CategoryResponseDto> PaginateEvents(List<Category> categories, PaginationRequestDto pagination)
        {
            var totalItems = categories.Count;
            var totalPages = (int)Math.Ceiling(totalItems / (double)pagination.PageSize);
            var currentPage = pagination.Page;

            var paginatedItems = categories
                .Skip((currentPage - 1) * pagination.PageSize)
                .Take(pagination.PageSize)
                .Select(EventMappingProfile.MapToResponseDto)
                .ToList();

            return new PaginatedResponseDto<CategoryResponseDto>
            {
                Items = paginatedItems,
                TotalItems = totalItems,
                TotalPages = totalPages,
                CurrentPage = currentPage,
                HasNextPage = currentPage < totalPages,
                HasPreviousPage = currentPage > 1
            };
        }

        public async Task<ApiResponse<PaginatedResponseDto<CategoryResponseDto>>> GetCategoriesByPaginateAsync(PaginationRequestDto pagination)
        {
            try
            {
                var categories = await _categoryRepository.GetAllCategoriesAsync();
                var paginatedCategories = PaginateEvents(categories, pagination);
                return ApiResponse<PaginatedResponseDto<CategoryResponseDto>>.Success(paginatedCategories);
            }
            catch (Exception ex)
            {
                return ApiResponse<PaginatedResponseDto<CategoryResponseDto>>.Fail(500, "An error occurred while retrieving paginated categories.");
            }
        }
        
        // New method with filtering
        public async Task<ApiResponse<PaginatedResponseDto<CategoryResponseDto>>> GetCategoriesWithFilterAsync(CategoryFilterDto filter)
        {
            try
            {
                var paginatedCategories = await _categoryRepository.GetCategoriesWithFilterAsync(filter);
                
                // Map Category entities to CategoryResponseDto
                var categoryDtos = paginatedCategories.Items.Select(EventMappingProfile.MapToResponseDto).ToList();
                
                var result = new PaginatedResponseDto<CategoryResponseDto>
                {
                    Items = categoryDtos,
                    TotalItems = paginatedCategories.TotalItems,
                    TotalPages = paginatedCategories.TotalPages,
                    CurrentPage = paginatedCategories.CurrentPage,
                    HasNextPage = paginatedCategories.HasNextPage,
                    HasPreviousPage = paginatedCategories.HasPreviousPage
                };
                
                return ApiResponse<PaginatedResponseDto<CategoryResponseDto>>.Success(result);
            }
            catch (Exception ex)
            {
                return ApiResponse<PaginatedResponseDto<CategoryResponseDto>>.Fail(500, "An error occurred while retrieving filtered categories.");
            }
        }
    }
} 