using SharedPref.Enums;
using Data.Mongo.Entities;
using IdentityService.Application.Common;

namespace IdentityService.Application.DTOs.Responses
{
    public class AccountResponseForCollaboratorDto
    {
        public Guid AccountId { get; set; }
        public Guid UserId { get; set; }
        public string Username { get; set; } = null!;
        public string FullName { get; set; } = null!;
        public string Email { get; set; } = null!;
        //public string Password { get; set; } = null!;
    }
} 