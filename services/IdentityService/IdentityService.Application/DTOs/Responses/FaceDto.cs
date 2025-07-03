namespace IdentityService.Application.DTOs.Responses
{
    public class FaceDto
    {
        public bool Flag { get; set; }
        public int Code { get; set; }
        public string Message { get; set; } = null!;
        public float[]? Data { get; set; }
    }
} 