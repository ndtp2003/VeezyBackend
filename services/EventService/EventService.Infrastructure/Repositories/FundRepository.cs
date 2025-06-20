using Data.Mongo;
using Data.Mongo.Entities;
using EventService.Application.Interfaces;
using Microsoft.Extensions.Logging;
using MongoDB.Driver;
using SharedPref.Enums;

namespace EventService.Infrastructure.Repositories
{
    public class FundRepository : IFundRepository
    {
        private readonly MongoDbContext _mongoDbContext;
        private readonly ILogger<FundRepository> _logger;

        public FundRepository(MongoDbContext mongoDbContext, ILogger<FundRepository> logger)
        {
            _mongoDbContext = mongoDbContext;
            _logger = logger;
        }

        public async Task<EventFund?> CreateEventFundAsync(EventFund eventFund)
        {
            try
            {
                // Check if fund already exists
                var existingFund = await _mongoDbContext.EventFunds
                    .Find(f => f.EventId == eventFund.EventId)
                    .FirstOrDefaultAsync();

                if (existingFund != null)
                {
                    _logger.LogWarning("Event fund already exists for EventId: {EventId}", eventFund.EventId);
                    return existingFund;
                }

                await _mongoDbContext.EventFunds.InsertOneAsync(eventFund);
                _logger.LogInformation("Successfully created event fund for EventId: {EventId}", eventFund.EventId);
                
                return eventFund;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating event fund for EventId: {EventId}", eventFund.EventId);
                return null;
            }
        }

        public async Task<EventFund?> GetEventFundByEventIdAsync(Guid eventId)
        {
            try
            {
                return await _mongoDbContext.EventFunds
                    .Find(f => f.EventId == eventId)
                    .FirstOrDefaultAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving event fund for EventId: {EventId}", eventId);
                return null;
            }
        }

        public async Task<bool> UpdateEventFundAsync(EventFund eventFund)
        {
            try
            {
                eventFund.UpdatedAt = DateTime.UtcNow;
                
                var result = await _mongoDbContext.EventFunds
                    .ReplaceOneAsync(f => f.EventId == eventFund.EventId, eventFund);
                
                return result.ModifiedCount > 0;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating event fund for EventId: {EventId}", eventFund.EventId);
                return false;
            }
        }

        public async Task<bool> DeleteEventFundAsync(Guid eventId)
        {
            try
            {
                var result = await _mongoDbContext.EventFunds
                    .DeleteOneAsync(f => f.EventId == eventId);
                
                return result.DeletedCount > 0;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting event fund for EventId: {EventId}", eventId);
                return false;
            }
        }
    }
} 