using Microsoft.Extensions.Options;

namespace Data.Postgre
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
            var url = $"{_settings.ProjectUrl}/storage/v1/object/{bucketName}/{fileName}";

            var content = new StreamContent(fileStream);
            content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("image/jpeg");

            var request = new HttpRequestMessage(HttpMethod.Post, url)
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

            return $"{_settings.ProjectUrl}/storage/v1/object/public/{bucketName}/{fileName}";
        }
    }
}
