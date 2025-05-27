using Data.Mongo.Entities;

namespace EventService.Application.Interfaces
{
    public interface IDiscountCodeRepository
    {
        Task<DiscountCode> CreateDiscountCodeAsync(DiscountCode discountCode);
        Task<DiscountCode?> GetDiscountCodeByIdAsync(Guid discountId);
        Task<DiscountCode?> GetDiscountCodeByCodeAsync(string eventId, string code);
        Task<List<DiscountCode>> GetDiscountCodesByEventIdAsync(string eventId);
        Task<DiscountCode> UpdateDiscountCodeAsync(DiscountCode discountCode);
        Task<bool> DeleteDiscountCodeAsync(Guid discountId);
        Task<bool> IsDiscountCodeExistsAsync(string eventId, string code, Guid? excludeId = null);
        Task<List<DiscountCode>> GetActiveDiscountCodesAsync(string eventId);
        Task<bool> IncrementUsageCountAsync(Guid discountId);
        Task<List<DiscountCode>> GetAllDiscountCodesAsync();
    }
} 