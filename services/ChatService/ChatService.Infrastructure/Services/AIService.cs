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
                    // Read streaming response - endpoint trả về text/plain, không phải JSON
                    var responseContent = await response.Content.ReadAsStringAsync();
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
