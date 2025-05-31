using Data.Postgre;
using EventService.Application.Interfaces;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;

namespace EventService.Infrastructure.Services
{
    public class StorageService : IStorageService
    {
        private readonly SupabaseStorageService _supabaseStorage;
        private readonly SupabaseSettings _settings;
        private const string BUCKET_NAME = "event-images";
        private const string BUCKET_NAME_NEWS = "news-images";
        private const string IMAGE_FOLDER = "images";
        private static readonly Regex s_base64Regex = new(@"^data:image\/[a-zA-Z]+;base64,", RegexOptions.Compiled);

        public StorageService(SupabaseStorageService supabaseStorage, IOptions<SupabaseSettings> settings)
        {
            _supabaseStorage = supabaseStorage;
            _settings = settings.Value;
        }

        public async Task<string> UploadEventImageAsync(string base64Image, string fileName)
        {
            try
            {
                // Xử lý base64 string
                var base64Data = s_base64Regex.Replace(base64Image, string.Empty);
                var imageBytes = Convert.FromBase64String(base64Data);

                // Lấy extension từ tên file gốc
                var extension = Path.GetExtension(fileName);
                
                // Tạo tên file unique bằng GUID
                var uniqueFileName = $"{Guid.NewGuid()}{extension}";
                var filePath = $"{IMAGE_FOLDER}/{uniqueFileName}";

                // Convert byte array to stream
                using var stream = new MemoryStream(imageBytes);

                // Upload lên Supabase
                var imageUrl = await _supabaseStorage.UploadImageAsync(stream, filePath, BUCKET_NAME);
                return imageUrl;
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"Failed to upload image: {ex.Message}", ex);
            }
        }

        public async Task<string> UploadNewsImageAsync(string base64Image, string fileName)
        {
            try
            {
                // Xử lý base64 string
                var base64Data = s_base64Regex.Replace(base64Image, string.Empty);
                var imageBytes = Convert.FromBase64String(base64Data);

                // Lấy extension từ tên file gốc
                var extension = Path.GetExtension(fileName);

                // Tạo tên file unique bằng GUID
                var uniqueFileName = $"{Guid.NewGuid()}{extension}";
                var filePath = $"{IMAGE_FOLDER}/{uniqueFileName}";

                // Convert byte array to stream
                using var stream = new MemoryStream(imageBytes);

                // Upload lên Supabase
                var imageUrl = await _supabaseStorage.UploadImageAsync(stream, filePath, BUCKET_NAME_NEWS);
                return imageUrl;
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"Failed to upload image: {ex.Message}", ex);
            }
        }

        public async Task<bool> DeleteImageAsync(string imageUrl)
        {
            try
            {
                // Lấy đường dẫn file từ URL
                var uri = new Uri(imageUrl);
                var path = uri.AbsolutePath;
                var filePath = path.Split(new[] { "/storage/v1/object/public/" + BUCKET_NAME + "/" }, StringSplitOptions.None)[1];

                // Tạo request để xóa file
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
                throw new InvalidOperationException($"Failed to delete image: {ex.Message}", ex);
            }
        }

        public async Task<bool> DeleteNewsImageAsync(string imageUrl)
        {
            try
            {
                // Lấy đường dẫn file từ URL
                var uri = new Uri(imageUrl);
                var path = uri.AbsolutePath;
                var filePath = path.Split(new[] { "/storage/v1/object/public/" + BUCKET_NAME_NEWS + "/" }, StringSplitOptions.None)[1];

                // Tạo request để xóa file
                var url = $"{_settings.ProjectUrl}/storage/v1/object/{BUCKET_NAME_NEWS}/{filePath}";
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
                throw new InvalidOperationException($"Failed to delete image: {ex.Message}", ex);
            }
        }
    }
} 