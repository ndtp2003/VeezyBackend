namespace EventService.Application.DTOs.Responses
{
    public class DiscountValidationResponseDto
    {
        public bool IsValid { get; set; }
        public string Message { get; set; } = null!;
        public decimal DiscountAmount { get; set; }
        public decimal FinalAmount { get; set; }
        public DiscountCodeResponseDto? DiscountCode { get; set; }
    }
} 