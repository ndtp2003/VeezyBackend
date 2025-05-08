using Microsoft.Extensions.Options;
using Data.Postgre;
using System.Text.Json;

namespace IdentityService.Infrastructure.Services
{
    public class SupabaseStorageService
    {
        private readonly HttpClient _httpClient;
        private readonly SupabaseSettings _settings;

        public SupabaseStorageService(HttpClient httpClient, IOptions<SupabaseSettings> options)
        {
            _httpClient = httpClient;
            _settings = options.Value;
        }

        public async Task<string> UploadImageAsync(Stream fileStream, string fileName, string bucketName)
        {
            // Upload directly to the public bucket
            var uploadUrl = $"{_settings.ProjectUrl}/storage/v1/object/{bucketName}/{fileName}";

            var content = new StreamContent(fileStream);
            content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("image/jpeg");

            var request = new HttpRequestMessage(HttpMethod.Post, uploadUrl)
            {
                Content = content
            };

            request.Headers.Add("apikey", _settings.ApiKey);
            request.Headers.Add("Authorization", $"Bearer {_settings.ApiKey}");

            var response = await _httpClient.SendAsync(request);
            if (!response.IsSuccessStatusCode)
            {
                var error = await response.Content.ReadAsStringAsync();
                throw new Exception($"Upload failed: {error}");
            }

            // Return the public URL for the uploaded file
            return $"{_settings.ProjectUrl}/storage/v1/object/public/{bucketName}/{fileName}";
        }
    }
} 