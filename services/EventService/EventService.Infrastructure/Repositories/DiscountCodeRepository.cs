using Data.Mongo;
using Data.Mongo.Entities;
using EventService.Application.Interfaces;
using EventService.Application.DTOs.Requests;
using EventService.Application.Common;
using Microsoft.Extensions.Options;
using MongoDB.Driver;
using MongoDB.Bson;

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
        
        // New method with filtering
        public async Task<PaginatedResponseDto<DiscountCode>> GetDiscountCodesWithFilterAsync(DiscountCodeFilterDto filter)
        {
            var builder = Builders<DiscountCode>.Filter;
            var filterDefinition = builder.Empty;
            
            // Search term filter
            if (!string.IsNullOrWhiteSpace(filter.SearchTerm))
            {
                var searchRegex = new BsonRegularExpression(filter.SearchTerm, "i");
                var searchFilter = builder.Regex(d => d.Code, searchRegex);
                filterDefinition = builder.And(filterDefinition, searchFilter);
            }
            
            // Event ID filter
            if (!string.IsNullOrWhiteSpace(filter.EventId))
            {
                filterDefinition = builder.And(filterDefinition, builder.Eq(d => d.EventId, filter.EventId));
            }
            
            // Discount type filter
            if (filter.DiscountType.HasValue)
            {
                filterDefinition = builder.And(filterDefinition, builder.Eq(d => d.DiscountType, filter.DiscountType.Value));
            }
            
            // IsExpired filter
            if (filter.IsExpired.HasValue)
            {
                var now = DateTime.UtcNow;
                if (filter.IsExpired.Value)
                {
                    filterDefinition = builder.And(filterDefinition, builder.Lt(d => d.ExpiredAt, now));
                }
                else
                {
                    filterDefinition = builder.And(filterDefinition, builder.Gte(d => d.ExpiredAt, now));
                }
            }
            
            // IsAvailable filter - simplified approach
            if (filter.IsAvailable.HasValue)
            {
                var now = DateTime.UtcNow;
                if (filter.IsAvailable.Value)
                {
                    // Available: not expired (we'll filter usage in memory if needed)
                    filterDefinition = builder.And(filterDefinition, builder.Gte(d => d.ExpiredAt, now));
                }
                else
                {
                    // Not available: expired
                    filterDefinition = builder.And(filterDefinition, builder.Lt(d => d.ExpiredAt, now));
                }
            }
            
            // Count total documents for pagination
            var totalItems = await _discountCodes.CountDocumentsAsync(filterDefinition);
            var totalPages = (int)Math.Ceiling(totalItems / (double)filter.PageSize);
            var skip = (filter.Page - 1) * filter.PageSize;
            
            // Build sort definition
            var sortDefinition = filter.SortBy?.ToLower() switch
            {
                "code" => filter.SortDescending ? Builders<DiscountCode>.Sort.Descending(d => d.Code) : Builders<DiscountCode>.Sort.Ascending(d => d.Code),
                "value" => filter.SortDescending ? Builders<DiscountCode>.Sort.Descending(d => d.Value) : Builders<DiscountCode>.Sort.Ascending(d => d.Value),
                "expiredat" => filter.SortDescending ? Builders<DiscountCode>.Sort.Descending(d => d.ExpiredAt) : Builders<DiscountCode>.Sort.Ascending(d => d.ExpiredAt),
                "createdat" => filter.SortDescending ? Builders<DiscountCode>.Sort.Descending(d => d.CreatedAt) : Builders<DiscountCode>.Sort.Ascending(d => d.CreatedAt),
                "usedcount" => filter.SortDescending ? Builders<DiscountCode>.Sort.Descending(d => d.UsedCount) : Builders<DiscountCode>.Sort.Ascending(d => d.UsedCount),
                "maxusage" => filter.SortDescending ? Builders<DiscountCode>.Sort.Descending(d => d.MaxUsage) : Builders<DiscountCode>.Sort.Ascending(d => d.MaxUsage),
                _ => Builders<DiscountCode>.Sort.Combine(
                    // Priority 1: Not expired first (ExpiredAt in descending order - future dates first)
                    Builders<DiscountCode>.Sort.Descending(d => d.ExpiredAt),
                    // Priority 2: Then by CreatedAt (newest first)
                    Builders<DiscountCode>.Sort.Descending(d => d.CreatedAt)
                )
            };
            
            // Execute query with pagination and sorting
            var discountCodes = await _discountCodes
                .Find(filterDefinition)
                .Sort(sortDefinition)
                .Skip(skip)
                .Limit(filter.PageSize)
                .ToListAsync();
            
            return new PaginatedResponseDto<DiscountCode>
            {
                Items = discountCodes,
                TotalItems = (int)totalItems,
                TotalPages = totalPages,
                CurrentPage = filter.Page,
                HasNextPage = filter.Page < totalPages,
                HasPreviousPage = filter.Page > 1
            };
        }
    }
} 