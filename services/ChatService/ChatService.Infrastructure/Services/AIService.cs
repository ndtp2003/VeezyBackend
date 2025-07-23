using ChatService.Application.DTOs;
using ChatService.Application.Interfaces;
using System.Text.Json;
using System.Text;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Configuration;

namespace ChatService.Infrastructure.Services
{
    public class AIService : IAIService
    {
        private readonly HttpClient _httpClient;
        private readonly ILogger<AIService> _logger;
        private readonly string _aiServiceBaseUrl;
        private readonly string _chatRequestEndpoint;
        private readonly string _ingestKnowledgeEndpoint;
        private readonly int _timeoutSeconds;

        public AIService(HttpClient httpClient, ILogger<AIService> logger, IConfiguration configuration)
        {
            _httpClient = httpClient;
            _logger = logger;
            _aiServiceBaseUrl = configuration["AIService:BaseUrl"] ?? "https://lovely-integral-buck.ngrok-free.app";
            _chatRequestEndpoint = configuration["AIService:Endpoints:ChatRequest"] ?? "/ai/process-chat-request-stream";
            _ingestKnowledgeEndpoint = configuration["AIService:Endpoints:IngestKnowledge"] ?? "/ai/ingest-knowledge";
            _timeoutSeconds = configuration.GetValue<int>("AIService:TimeoutSeconds", 60);
        }

        public async Task<AIChatResponseDto?> ProcessChatRequestAsync(string userQuestion, string? eventId = null)
        {
            try
            {
                _logger.LogInformation("[AIService] Processing chat request - Question: {Question}, EventId: {EventId}", userQuestion, eventId);

                var requestData = new
                {
                    user_question = userQuestion,
                    eventId = eventId
                };

                var json = JsonSerializer.Serialize(requestData);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                // Set timeout for streaming response
                var timeoutCts = new CancellationTokenSource(TimeSpan.FromSeconds(_timeoutSeconds));
                var response = await _httpClient.PostAsync($"{_aiServiceBaseUrl}{_chatRequestEndpoint}", content, timeoutCts.Token);
                
                if (response.IsSuccessStatusCode)
                {
                    // Read streaming response - xử lý streaming data từ AI service
                    var responseContent = await ReadStreamingResponseAsync(response, timeoutCts.Token);
                    _logger.LogInformation("[AIService] AI streaming response received successfully - Length: {Length}", responseContent?.Length ?? 0);
                    
                    // Endpoint trả về streaming text, không phải JSON object
                    var answer = !string.IsNullOrEmpty(responseContent) ? responseContent.Trim() : "Xin lỗi, tôi không thể trả lời câu hỏi này lúc này.";
                    
                    return new AIChatResponseDto
                    {
                        Answer = answer,
                        Sources = new List<string>() // Streaming endpoint không trả về sources riêng biệt
                    };
                }
                else
                {
                    var errorContent = await response.Content.ReadAsStringAsync();
                    _logger.LogWarning("[AIService] AI service returned error - Status: {Status}, Content: {Content}", 
                        response.StatusCode, errorContent);
                    
                    return null;
                }
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, "[AIService] HTTP request failed");
                return null;
            }
            catch (TaskCanceledException ex) when (ex.InnerException is TimeoutException)
            {
                _logger.LogError(ex, "[AIService] Request timeout");
                return null;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[AIService] Unexpected error processing chat request");
                return null;
            }
        }

        private async Task<string> ReadStreamingResponseAsync(HttpResponseMessage response, CancellationToken cancellationToken)
        {
            try
            {
                var contentType = response.Content.Headers.ContentType?.MediaType;
                _logger.LogInformation("[AIService] Response Content-Type: {ContentType}", contentType);

                // Nếu là streaming response (text/plain hoặc text/event-stream)
                if (contentType == "text/plain" || contentType == "text/event-stream" || contentType == "application/octet-stream")
                {
                    using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
                    using var reader = new StreamReader(stream);
                    
                    var stringBuilder = new StringBuilder();
                    var buffer = new char[1024];
                    int bytesRead;
                    
                    _logger.LogInformation("[AIService] Starting to read streaming response...");
                    
                    while ((bytesRead = await reader.ReadAsync(buffer, 0, buffer.Length, cancellationToken)) > 0)
                    {
                        var chunk = new string(buffer, 0, bytesRead);
                        stringBuilder.Append(chunk);
                        
                        // Log progress cho streaming dài
                        if (stringBuilder.Length % 1000 == 0)
                        {
                            _logger.LogInformation("[AIService] Streaming progress: {Length} characters received", stringBuilder.Length);
                        }
                    }
                    
                    var result = stringBuilder.ToString();
                    _logger.LogInformation("[AIService] Streaming complete. Total length: {Length}", result.Length);
                    return result;
                }
                else
                {
                    // Fallback: đọc như regular response
                    _logger.LogInformation("[AIService] Non-streaming response, reading normally");
                    return await response.Content.ReadAsStringAsync(cancellationToken);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[AIService] Error reading streaming response");
                return await response.Content.ReadAsStringAsync(cancellationToken); // Fallback
            }
        }

        public async Task<bool> IngestEventKnowledgeAsync(string eventId, string eventDescription)
        {
            try
            {
                _logger.LogInformation("[AIService] Ingesting knowledge for event: {EventId}", eventId);

                var requestData = new { eventId = eventId };
                var json = JsonSerializer.Serialize(requestData);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = await _httpClient.PostAsync($"{_aiServiceBaseUrl}{_ingestKnowledgeEndpoint}", content);
                
                if (response.IsSuccessStatusCode)
                {
                    var responseContent = await response.Content.ReadAsStringAsync();
                    _logger.LogInformation("[AIService] Knowledge ingestion successful for event: {EventId}. Response: {Response}", 
                        eventId, responseContent);
                    return true;
                }
                else
                {
                    var errorContent = await response.Content.ReadAsStringAsync();
                    _logger.LogWarning("[AIService] Knowledge ingestion failed - Status: {Status}, Content: {Content}", 
                        response.StatusCode, errorContent);
                    
                    return false;
                }
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, "[AIService] HTTP request failed during knowledge ingestion");
                return false;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[AIService] Unexpected error during knowledge ingestion");
                return false;
            }
        }
    }
}
