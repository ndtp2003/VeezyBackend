using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace IdentityService.Application.DTOs.Responses
{
    public class LoginFaceFromAIResponse
    {
        [JsonPropertyName("message")]
        public string Message { get; set; } = null!;
        
        [JsonPropertyName("identified_person")]
        public IdentifiedPersonDto? IdentifiedPerson { get; set; }
        
        [JsonPropertyName("login_successful")]
        public bool LoginSuccessful { get; set; }
        
        [JsonPropertyName("threshold_used")]
        public float? ThresholdUsed { get; set; }
    }

    public class IdentifiedPersonDto
    {
        [JsonPropertyName("_id")]
        public string _id { get; set; } = null!;
        
        [JsonPropertyName("username")]
        public string Username { get; set; } = null!;
        
        [JsonPropertyName("distance")]
        public float Distance { get; set; }
    }
}
