using Data.Mongo.Entities;

namespace IdentityService.Application.Interfaces
{
    public interface IVerificationCodeRepository
    {
        Task<VerificationCode> CreateVerificationCodeAsync(string email, string type);
        Task<VerificationCode?> GetValidVerificationCodeAsync(string email, string code, string type);
        Task<bool> MarkVerificationCodeAsUsedAsync(Guid verificationId);
        Task<VerificationCode?> GetPendingVerificationCodeAsync(string email, string type);
        Task<bool> DeleteVerificationCodesByEmailAsync(string email);
    }
} 