using Data.Mongo;
using Data.Mongo.Entities;
using EventService.Application.Interfaces;
using Microsoft.Extensions.Options;
using MongoDB.Driver;

namespace EventService.Infrastructure.Repositories
{
    public class DiscountCodeRepository : IDiscountCodeRepository
    {
        private readonly IMongoCollection<DiscountCode> _discountCodes;

        public DiscountCodeRepository(IOptions<MongoDbSettings> settings)
        {
            var client = new MongoClient(settings.Value.ConnectionString);
            var database = client.GetDatabase(settings.Value.DatabaseName);
            _discountCodes = database.GetCollection<DiscountCode>("DiscountCodes");
        }

        public async Task<DiscountCode> CreateDiscountCodeAsync(DiscountCode discountCode)
        {
            await _discountCodes.InsertOneAsync(discountCode);
            return discountCode;
        }

        public async Task<DiscountCode?> GetDiscountCodeByIdAsync(Guid discountId)
        {
            return await _discountCodes.Find(d => d.DiscountId == discountId).FirstOrDefaultAsync();
        }

        public async Task<DiscountCode?> GetDiscountCodeByCodeAsync(string eventId, string code)
        {
            return await _discountCodes.Find(d => d.EventId == eventId && d.Code == code).FirstOrDefaultAsync();
        }

        public async Task<List<DiscountCode>> GetDiscountCodesByEventIdAsync(string eventId)
        {
            return await _discountCodes.Find(d => d.EventId == eventId).ToListAsync();
        }
        public async Task<List<DiscountCode>> GetAllDiscountCodesAsync()
        {
            return await _discountCodes.Find(_ => true).ToListAsync();
        }

        public async Task<DiscountCode> UpdateDiscountCodeAsync(DiscountCode discountCode)
        {
            await _discountCodes.ReplaceOneAsync(d => d.DiscountId == discountCode.DiscountId, discountCode);
            return discountCode;
        }

        public async Task<bool> DeleteDiscountCodeAsync(Guid discountId)
        {
            var result = await _discountCodes.DeleteOneAsync(d => d.DiscountId == discountId);
            return result.DeletedCount > 0;
        }

        public async Task<bool> IsDiscountCodeExistsAsync(string eventId, string code, Guid? excludeId = null)
        {
            var filter = Builders<DiscountCode>.Filter.And(
                Builders<DiscountCode>.Filter.Eq(d => d.EventId, eventId),
                Builders<DiscountCode>.Filter.Eq(d => d.Code, code)
            );

            if (excludeId.HasValue)
            {
                filter = Builders<DiscountCode>.Filter.And(
                    filter,
                    Builders<DiscountCode>.Filter.Ne(d => d.DiscountId, excludeId.Value)
                );
            }

            var count = await _discountCodes.CountDocumentsAsync(filter);
            return count > 0;
        }

        public async Task<List<DiscountCode>> GetActiveDiscountCodesAsync(string eventId)
        {
            var now = DateTime.UtcNow;
            return await _discountCodes.Find(d => 
                d.EventId == eventId && 
                d.ExpiredAt > now && 
                d.UsedCount < d.MaxUsage
            ).ToListAsync();
        }

        public async Task<bool> IncrementUsageCountAsync(Guid discountId)
        {
            var update = Builders<DiscountCode>.Update.Inc(d => d.UsedCount, 1);
            var result = await _discountCodes.UpdateOneAsync(d => d.DiscountId == discountId, update);
            return result.ModifiedCount > 0;
        }
    }
} 