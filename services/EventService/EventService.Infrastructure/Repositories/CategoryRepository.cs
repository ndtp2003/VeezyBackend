using Data.Mongo;
using Data.Mongo.Entities;
using EventService.Application.Interfaces;
using Microsoft.Extensions.Options;
using MongoDB.Driver;

namespace EventService.Infrastructure.Repositories
{
    public class CategoryRepository : ICategoryRepository
    {
        private readonly IMongoCollection<Category> _categories;
        private readonly IMongoCollection<Event> _events;

        public CategoryRepository(IOptions<MongoDbSettings> settings)
        {
            var client = new MongoClient(settings.Value.ConnectionString);
            var database = client.GetDatabase(settings.Value.DatabaseName);
            _categories = database.GetCollection<Category>("Categories");
            _events = database.GetCollection<Event>("Events");
        }

        public async Task<Category> CreateCategoryAsync(Category category)
        {
            await _categories.InsertOneAsync(category);
            return category;
        }

        public async Task<Category?> GetCategoryByIdAsync(Guid categoryId)
        {
            return await _categories.Find(c => c.CategoryId == categoryId).FirstOrDefaultAsync();
        }

        public async Task<List<Category>> GetAllCategoriesAsync()
        {
            return await _categories.Find(_ => true).ToListAsync();
        }

        public async Task<Category> UpdateCategoryAsync(Category category)
        {
            await _categories.ReplaceOneAsync(c => c.CategoryId == category.CategoryId, category);
            return category;
        }

        public async Task<bool> DeleteCategoryAsync(Guid categoryId)
        {
            var result = await _categories.DeleteOneAsync(c => c.CategoryId == categoryId);
            return result.DeletedCount > 0;
        }

        public async Task<bool> IsCategoryUsedInEventsAsync(Guid categoryId)
        {
            var categoryIdString = categoryId.ToString();
            var eventCount = await _events.CountDocumentsAsync(e => e.CategoryIds.Contains(categoryIdString));
            return eventCount > 0;
        }

        public async Task<bool> IsCategoryNameExistsAsync(string categoryName, Guid? excludeCategoryId = null)
        {
            if (excludeCategoryId.HasValue)
            {
                // Kiểm tra trùng tên, loại trừ category hiện tại (dùng cho update)
                return await _categories.Find(c => 
                    c.CategoryName.ToLower() == categoryName.ToLower() && 
                    c.CategoryId != excludeCategoryId.Value
                ).AnyAsync();
            }
            
            // Kiểm tra trùng tên (dùng cho create)
            return await _categories.Find(c => 
                c.CategoryName.ToLower() == categoryName.ToLower()
            ).AnyAsync();
        }
    }
} 