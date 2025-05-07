using Data.Mongo.Entities;

namespace IdentityService.Application.Interfaces
{
    public interface IJwtService
    {
        string GenerateAccessToken(Account account);
        string GenerateRefreshToken();
        Task<AuthSession?> GetSessionByRefreshTokenAsync(string refreshToken);
        Task<bool> RevokeSessionAsync(Guid sessionId);
        Task<bool> RevokeAllSessionsAsync(Guid accountId);
        Task<bool> UpdateSessionLastUsedAsync(Guid sessionId);
    }
} 