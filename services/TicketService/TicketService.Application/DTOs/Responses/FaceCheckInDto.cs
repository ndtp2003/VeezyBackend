namespace TicketService.Application.DTOs.Responses;

public class FaceCheckInDto
{
    public bool Flag { get; set; }
    public int Code { get; set; }
    public string Message { get; set; } = null!;
    public string? Data { get; set; } // OrderId from AI service
}

public class FaceCheckInFromAIResponse
{
    public bool CheckInSuccessful { get; set; }
    public string? Message { get; set; }
    public string? OrderId { get; set; }
} 