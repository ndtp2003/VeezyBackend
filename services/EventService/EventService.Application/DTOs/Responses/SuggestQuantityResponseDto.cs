using System.Text.Json.Serialization;

namespace EventService.Application.DTOs.Responses
{
    public class SuggestQuantityResponseDto
    {
        [JsonPropertyName("suggested_quantity")]
        public int SuggestedQuantity { get; set; }
    }
} 