using Data.Mongo.Entities;

namespace EventService.Application.Interfaces
{
    public interface INewsRepository
    {
        Task<News> CreateNewsAsync(News news);
        Task<News?> GetNewsByIdAsync(Guid newsId);
        Task<List<News>> GetNewsByAuthorAsync(string authorId);
        Task<List<News>> GetNewsByEventAsync(string eventId);
        Task<List<News>> GetAllNewsAsync();
        Task<List<News>> GetAllNewsHomeAsync();
        Task<List<News>> GetAllNewsActiveAsync();
        Task<List<News>> GetAllNewsInactiveAsync();
        Task<News> UpdateNewsAsync(News news);
        Task<bool> DeleteNewsAsync(Guid newsId);
    }
} 