using Data.Mongo;
using Data.Mongo.Entities;
using Microsoft.Extensions.Options;
using MongoDB.Driver;
using TicketService.Domain.Interfaces;

namespace TicketService.Infrastructure.Repositories;

public class TicketIssuedRepository : ITicketIssuedRepository
{
    private readonly IMongoCollection<TicketIssued> _ticketIssued;
    private readonly IMongoCollection<CheckInLog> _checkInLog;

    public TicketIssuedRepository(IOptions<MongoDbSettings> settings)
    {
        var client = new MongoClient(settings.Value.ConnectionString);
        var database = client.GetDatabase(settings.Value.DatabaseName);
        _ticketIssued = database.GetCollection<TicketIssued>("TicketIssueds");
        _checkInLog = database.GetCollection<CheckInLog>("CheckInLogs");
    }

    public async Task<TicketIssued> CreateAsync(TicketIssued ticketIssued)
    {
        await _ticketIssued.InsertOneAsync(ticketIssued);
        return ticketIssued;
    }

    public async Task<CheckInLog> CreateCheckInLogAsync(CheckInLog checkInLog)
    {
        await _checkInLog.InsertOneAsync(checkInLog);
        return checkInLog;
    }

    public async Task<List<TicketIssued>> CreateBulkAsync(List<TicketIssued> ticketIssued)
    {
        await _ticketIssued.InsertManyAsync(ticketIssued);
        return ticketIssued;
    }

    public async Task<TicketIssued?> GetByIdAsync(string issuedId)
    {
        var filter = Builders<TicketIssued>.Filter.Eq(x => x.IssuedId.ToString(), issuedId);
        return await _ticketIssued.Find(filter).FirstOrDefaultAsync();
    }

    public async Task<List<TicketIssued>> GetByOrderIdAsync(string orderId)
    {
        var filter = Builders<TicketIssued>.Filter.Eq(x => x.TicketOrderId, orderId);
        return await _ticketIssued.Find(filter).ToListAsync();
    }

    public async Task<List<TicketIssued>> GetByEventIdAsync(string eventId)
    {
        var filter = Builders<TicketIssued>.Filter.Eq(x => x.EventId, eventId);
        return await _ticketIssued.Find(filter).ToListAsync();
    }

    public async Task<TicketIssued?> GetByQrCodeAsync(string qrCode)
    {
        var filter = Builders<TicketIssued>.Filter.Eq(x => x.QrCode, qrCode);
        return await _ticketIssued.Find(filter).FirstOrDefaultAsync();
    }

    public async Task<TicketIssued> UpdateAsync(TicketIssued ticketIssued)
    {
        var filter = Builders<TicketIssued>.Filter.Eq(x => x.IssuedId, ticketIssued.IssuedId);
        await _ticketIssued.ReplaceOneAsync(filter, ticketIssued);
        return ticketIssued;
    }

    public async Task<bool> DeleteAsync(string issuedId)
    {
        var filter = Builders<TicketIssued>.Filter.Eq(x => x.IssuedId.ToString(), issuedId);
        var result = await _ticketIssued.DeleteOneAsync(filter);
        return result.DeletedCount > 0;
    }

    public async Task<List<TicketIssued>> GetByEmailAsync(string email)
    {
        var filter = Builders<TicketIssued>.Filter.Eq(x => x.IssuedToEmail, email);
        return await _ticketIssued.Find(filter).ToListAsync();
    }
} 