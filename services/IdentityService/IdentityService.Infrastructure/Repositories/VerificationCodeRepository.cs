using Data.Mongo;
using Data.Mongo.Entities;
using MongoDB.Driver;
using IdentityService.Application.Interfaces;

namespace IdentityService.Infrastructure.Repositories
{
    public class VerificationCodeRepository : IVerificationCodeRepository
    {
        private readonly IMongoCollection<VerificationCode> _verificationCodes;

        public VerificationCodeRepository(MongoDbContext mongoDbContext)
        {
            _verificationCodes = mongoDbContext.VerificationCodes;
        }

        public async Task<VerificationCode> CreateVerificationCodeAsync(string email, string type)
        {
            var verificationCode = new VerificationCode
            {
                VerificationId = Guid.NewGuid(),
                Email = email,
                Code = GenerateVerificationCode(),
                Type = type,
                IsUsed = false,
                ExpiresAt = DateTime.UtcNow.AddMinutes(15),
                CreatedAt = DateTime.UtcNow
            };

            await _verificationCodes.InsertOneAsync(verificationCode);
            return verificationCode;
        }

        public async Task<VerificationCode?> GetValidVerificationCodeAsync(string email, string code, string type)
        {
            return await _verificationCodes
                .Find(v => v.Email == email && 
                          v.Code == code && 
                          v.Type == type && 
                          !v.IsUsed && 
                          v.ExpiresAt > DateTime.UtcNow)
                .FirstOrDefaultAsync();
        }

        public async Task<bool> MarkVerificationCodeAsUsedAsync(Guid verificationId)
        {
            var update = Builders<VerificationCode>.Update.Set(v => v.IsUsed, true);
            var result = await _verificationCodes.UpdateOneAsync(
                v => v.VerificationId == verificationId,
                update);
            return result.ModifiedCount > 0;
        }

        public async Task<VerificationCode?> GetPendingVerificationCodeAsync(string email, string type)
        {
            return await _verificationCodes
                .Find(v => v.Email == email && 
                          v.Type == type && 
                          !v.IsUsed && 
                          v.ExpiresAt > DateTime.UtcNow)
                .FirstOrDefaultAsync();
        }

        public async Task<bool> DeleteVerificationCodesByEmailAsync(string email)
        {
            var result = await _verificationCodes.DeleteManyAsync(v => v.Email == email);
            return result.DeletedCount > 0;
        }

        private string GenerateVerificationCode()
        {
            return new Random().Next(100000, 999999).ToString();
        }
    }
} 