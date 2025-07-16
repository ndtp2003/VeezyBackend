namespace TicketService.Application.DTOs.Responses;

/// <summary>
/// ✅ CORRECT: Matches AI service format for buy_ticket_enroll_face
/// Success: {"message": "...", "embedding": [...]}
/// Error: {"error": "..."}
/// </summary>
public class AIBuyTicketResponse
{
    public string? Message { get; set; }    // Present in success response
    public string? Error { get; set; }      // Present in error response  
    public float[]? Embedding { get; set; } // Present in success response
}

/// <summary>
/// ✅ CORRECT: Matches AI service format for check_in_face
/// Success: {"message": "...", "orderId": "...", "distance": 0.1234}
/// Error: {"error": "..."}
/// </summary>
public class AICheckInResponse
{
    public string? Message { get; set; }    // Present in success response
    public string? Error { get; set; }      // Present in error response
    public string? OrderId { get; set; }    // Present in success response (case-sensitive!)
    public double? Distance { get; set; }   // Present in success response
}

/// <summary>
/// Helper class to determine if AI response is success or error
/// </summary>
public static class AIResponseHelper
{
    public static bool IsSuccess(AIBuyTicketResponse response)
    {
        return !string.IsNullOrEmpty(response?.Message) && response.Error == null;
    }
    
    public static bool IsSuccess(AICheckInResponse response)
    {
        return !string.IsNullOrEmpty(response?.Message) && response.Error == null;
    }
    
    public static string GetErrorMessage(AIBuyTicketResponse response)
    {
        return response?.Error ?? "Unknown error from AI service";
    }
    
    public static string GetErrorMessage(AICheckInResponse response)
    {
        return response?.Error ?? "Unknown error from AI service"; 
    }
} 