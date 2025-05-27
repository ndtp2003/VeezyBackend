using System.ComponentModel.DataAnnotations;

namespace EventService.Application.DTOs.Requests
{
    public class ValidateDiscountCodeDto
    {
        [Required]
        public string EventId { get; set; } = null!;

        [Required]
        public string Code { get; set; } = null!;

        [Required]
        [Range(0.01, double.MaxValue, ErrorMessage = "Order amount must be greater than 0")]
        public decimal OrderAmount { get; set; }
    }
} 