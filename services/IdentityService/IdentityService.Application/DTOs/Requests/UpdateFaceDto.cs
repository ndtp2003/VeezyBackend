using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;
using SharedPref.Enums;

namespace IdentityService.Application.DTOs.Requests
{
    public class UpdateFaceDto
    {
        //[Required]
        public float[]? FaceEmbedding { get; set; } = null!;
        public Guid? AccountId { get; set; } = null!;
        [Required]
        public IFormFile? FaceImage { get; set; }
    }
} 