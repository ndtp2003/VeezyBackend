using Data.Mongo;
using Data.Mongo.Entities;
using EventService.Application.Interfaces;
using Microsoft.Extensions.Options;
using MongoDB.Driver;

namespace EventService.Infrastructure.Repositories
{
    public class NewsRepository : INewsRepository
    {
        private readonly IMongoCollection<News> _news;

        public NewsRepository(IOptions<MongoDbSettings> settings)
        {
            var client = new MongoClient(settings.Value.ConnectionString);
            var database = client.GetDatabase(settings.Value.DatabaseName);
            _news = database.GetCollection<News>("News");
        }

        public async Task<News> CreateNewsAsync(News news)
        {
            await _news.InsertOneAsync(news);
            return news;
        }
        public async Task<News?> GetNewsByIdAsync(Guid newsId)
        {
            return await _news.Find(n => n.NewsId == newsId).FirstOrDefaultAsync();
        }
        public async Task<List<News>> GetNewsByEventAsync(string eventId)
        {
            return await _news.Find(n => n.EventId == eventId).ToListAsync();
        }
        public async Task<List<News>> GetNewsByAuthorAsync(string authorId)
        {
            return await _news.Find(n => n.AuthorId == authorId).ToListAsync();
        }
        public async Task<List<News>> GetAllNewsAsync()
        {
            return await _news.Find(_ => true).ToListAsync();
        }
        public async Task<List<News>> GetAllNewsHomeAsync()
        {
            return await _news.Find(n => n.Status == true).ToListAsync();
        }
        public async Task<List<News>> GetAllNewsActiveAsync()
        {
            return await _news.Find(n => n.Status == true).ToListAsync();
        }
        public async Task<List<News>> GetAllNewsInactiveAsync()
        {
            return await _news.Find(n => n.Status == false).ToListAsync();
        }
        public async Task<News> UpdateNewsAsync(News news)
        {
            await _news.ReplaceOneAsync(n => n.NewsId == news.NewsId, news);
            return news;
        }
        public async Task<bool> DeleteNewsAsync(Guid newsId)
        {
            var result = await _news.DeleteOneAsync(n => n.NewsId == newsId);
            return result.DeletedCount > 0;
        }
    }
} 