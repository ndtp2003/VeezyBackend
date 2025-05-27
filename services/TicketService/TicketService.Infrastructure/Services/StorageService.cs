using Data.Postgre;
using Microsoft.Extensions.Options;
using TicketService.Application.Interfaces;

namespace TicketService.Infrastructure.Services;

public class StorageService : IStorageService
{
    private readonly SupabaseStorageService _supabaseStorage;
    private readonly SupabaseSettings _settings;
    private const string BUCKET_NAME = "tickets-qr";

    public StorageService(SupabaseStorageService supabaseStorage, IOptions<SupabaseSettings> settings)
    {
        _supabaseStorage = supabaseStorage;
        _settings = settings.Value;
    }

    public async Task<string> UploadQrCodeImageAsync(byte[] imageBytes, string fileName)
    {
        try
        {
            // Convert byte array to stream
            using var stream = new MemoryStream(imageBytes);

            // Upload to Supabase
            var imageUrl = await _supabaseStorage.UploadImageAsync(stream, fileName, BUCKET_NAME);
            return imageUrl;
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"Failed to upload QR code image: {ex.Message}", ex);
        }
    }

    public async Task<bool> DeleteQrCodeImageAsync(string imageUrl)
    {
        try
        {
            // Extract file path from URL
            var uri = new Uri(imageUrl);
            var path = uri.AbsolutePath;
            var filePath = path.Split(new[] { "/storage/v1/object/public/" + BUCKET_NAME + "/" }, StringSplitOptions.None)[1];

            // Create delete request
            var url = $"{_settings.ProjectUrl}/storage/v1/object/{BUCKET_NAME}/{filePath}";
            using var request = new HttpRequestMessage(HttpMethod.Delete, url);
            request.Headers.Add("apikey", _settings.ApiKey);
            request.Headers.Add("Authorization", $"Bearer {_settings.ApiKey}");

            using var client = new HttpClient();
            var response = await client.SendAsync(request);
            
            if (!response.IsSuccessStatusCode)
            {
                var error = await response.Content.ReadAsStringAsync();
                throw new Exception($"Delete failed: {error}");
            }

            return true;
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"Failed to delete QR code image: {ex.Message}", ex);
        }
    }
} 