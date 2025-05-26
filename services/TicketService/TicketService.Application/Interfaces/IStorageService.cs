namespace TicketService.Application.Interfaces;
 
public interface IStorageService
{
    Task<string> UploadQrCodeImageAsync(byte[] imageBytes, string fileName);
    Task<bool> DeleteQrCodeImageAsync(string imageUrl);
} 