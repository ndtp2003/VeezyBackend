using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace IdentityService.Application.DTOs.Responses
{
    public class EmbeddingResponse
    {
        public bool Success { get; set; }
        public string? Message { get; set; }
        public float[]? Embedding { get; set; }
    }
}
