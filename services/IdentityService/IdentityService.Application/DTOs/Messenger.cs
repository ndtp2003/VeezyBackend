using System.ComponentModel.DataAnnotations;
using SharedPref.Enums;

namespace IdentityService.Application.DTOs
{
    public class Messenger
    {
        [Required]
        public string Status { get; set; }

        [Required]
        public bool Flag { get; set; }

        [Required]
        public int Code { get; set; }

        public object? Data { get; set; }
    }
}