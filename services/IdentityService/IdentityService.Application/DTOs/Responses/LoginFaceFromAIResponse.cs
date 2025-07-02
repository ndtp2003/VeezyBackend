using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace IdentityService.Application.DTOs.Responses
{
    public class LoginFaceFromAIResponse
    {
        public string Message { get; set; } = null!;
        public IdentifiedPersonDto? IdentifiedPerson { get; set; }
        public bool LoginSuccessful { get; set; }
        public float? ThresholdUsed { get; set; }
    }

    public class IdentifiedPersonDto
    {
        public string _id { get; set; } = null!;
        public string Username { get; set; } = null!;
        public float Distance { get; set; }
    }
}
