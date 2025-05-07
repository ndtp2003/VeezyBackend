using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Data.Mongo;
using Data.Mongo.Entities;
using IdentityService.Application.Interfaces;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using MongoDB.Driver;

namespace IdentityService.Infrastructure.Services
{
    public class JwtService : IJwtService
    {
        private readonly JwtSettings _jwtSettings;
        private readonly MongoDbContext _mongoDbContext;

        public JwtService(IOptions<JwtSettings> jwtSettings, MongoDbContext mongoDbContext)
        {
            _jwtSettings = jwtSettings.Value;
            _mongoDbContext = mongoDbContext;
        }

        public string GenerateAccessToken(Account account)
        {
            var claims = new[]
            {
                new Claim(JwtRegisteredClaimNames.Sub, account.AccountId.ToString()),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
                new Claim(ClaimTypes.Name, account.Username),
                new Claim(ClaimTypes.Email, account.Email),
                new Claim(ClaimTypes.Role, account.Role.ToString())
            };

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwtSettings.Secret));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                issuer: _jwtSettings.Issuer,
                audience: _jwtSettings.Audience,
                claims: claims,
                expires: DateTime.UtcNow.AddMinutes(_jwtSettings.AccessTokenExpirationMinutes),
                signingCredentials: creds
            );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        public string GenerateRefreshToken()
        {
            return Guid.NewGuid().ToString();
        }

        public async Task<AuthSession?> GetSessionByRefreshTokenAsync(string refreshToken)
        {
            return await _mongoDbContext.AuthSessions
                .Find(x => x.RefreshToken == refreshToken && x.IsActive && x.ExpiresAt > DateTime.UtcNow)
                .FirstOrDefaultAsync();
        }

        public async Task<bool> RevokeSessionAsync(Guid sessionId)
        {
            var update = Builders<AuthSession>.Update
                .Set(x => x.IsActive, false)
                .Set(x => x.LastUsedAt, DateTime.UtcNow);

            var result = await _mongoDbContext.AuthSessions
                .UpdateOneAsync(x => x.SessionId == sessionId, update);

            return result.ModifiedCount > 0;
        }

        public async Task<bool> RevokeAllSessionsAsync(Guid accountId)
        {
            var update = Builders<AuthSession>.Update
                .Set(x => x.IsActive, false)
                .Set(x => x.LastUsedAt, DateTime.UtcNow);

            var result = await _mongoDbContext.AuthSessions
                .UpdateManyAsync(x => x.AccountId == accountId && x.IsActive, update);

            return result.ModifiedCount > 0;
        }

        public async Task<bool> UpdateSessionLastUsedAsync(Guid sessionId)
        {
            var update = Builders<AuthSession>.Update
                .Set(x => x.LastUsedAt, DateTime.UtcNow);

            var result = await _mongoDbContext.AuthSessions
                .UpdateOneAsync(x => x.SessionId == sessionId, update);

            return result.ModifiedCount > 0;
        }
    }

    public class JwtSettings
    {
        public string Secret { get; set; } = null!;
        public string Issuer { get; set; } = null!;
        public string Audience { get; set; } = null!;
        public int AccessTokenExpirationMinutes { get; set; }
        public int RefreshTokenExpirationDays { get; set; }
    }
} 