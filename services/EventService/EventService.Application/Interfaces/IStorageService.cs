namespace EventService.Application.Interfaces
{
    public interface IStorageService
    {
        Task<string> UploadEventImageAsync(string base64Image, string fileName);
        Task<string> UploadNewsImageAsync(string base64Image, string fileName);
        Task<bool> DeleteImageAsync(string imageUrl);
        Task<bool> DeleteNewsImageAsync(string imageUrl);
    }
} 