namespace IdentityService.Application.DTOs.Responses
{
    public class UserCategoryDto
    {
        public Guid CategoryId { get; set; }
        public string CategoryName { get; set; } = null!;
    }
} 