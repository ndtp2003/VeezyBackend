using System.ComponentModel.DataAnnotations;
using SharedPref.Enums;

namespace EventService.Application.DTOs.Requests
{
    public class CreateDiscountCodeDto
    {
        [Required]
        public string EventId { get; set; } = null!;

        [Required]
        [StringLength(20, MinimumLength = 3)]
        public string Code { get; set; } = null!;

        [Required]
        public DiscountType DiscountType { get; set; }

        [Required]
        [Range(0.01, double.MaxValue, ErrorMessage = "Value must be greater than 0")]
        public decimal Value { get; set; }

        [Range(0, double.MaxValue, ErrorMessage = "Minimum must be greater than or equal to 0")]
        public decimal? Minimum { get; set; }

        [Range(0, double.MaxValue, ErrorMessage = "Maximum must be greater than or equal to 0")]
        public decimal? Maximum { get; set; }

        [Required]
        [Range(1, int.MaxValue, ErrorMessage = "Max usage must be at least 1")]
        public int MaxUsage { get; set; }

        [Required]
        public DateTime ExpiredAt { get; set; }
    }
} 