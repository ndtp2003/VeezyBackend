namespace IdentityService.Application.DTOs.Responses
{
    public class FaceLoginDto
    {
        public bool Flag { get; set; }
        public int Code { get; set; }
        public string Message { get; set; } = null!;
        public IdentifiedPersonDto? Data { get; set; }
    }
} 