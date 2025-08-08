using Data.Mongo;
using Data.Mongo.Entities;
using Microsoft.Extensions.Options;
using MongoDB.Driver;
using TicketService.Domain.Interfaces;
using MongoDB.Bson;
using TicketService.Domain.ExportDtos;

namespace TicketService.Infrastructure.Repositories;

public class TicketIssuedRepository : ITicketIssuedRepository
{
    private readonly IMongoCollection<TicketIssued> _ticketIssued;
    private readonly IMongoCollection<CheckInLog> _checkInLog;
    private readonly IMongoCollection<User> _users;
    private readonly IMongoCollection<Ticket> _tickets;
    private readonly IMongoCollection<Event> _events;
    private readonly IMongoCollection<Attendance> _attendances;
    private readonly IMongoCollection<Account> _accounts;
    private readonly IMongoCollection<TicketOrder> _ticketOrders;
    private readonly IMongoCollection<FaceLog> _faceLogs;

    public TicketIssuedRepository(IOptions<MongoDbSettings> settings)
    {
        var client = new MongoClient(settings.Value.ConnectionString);
        var database = client.GetDatabase(settings.Value.DatabaseName);
        _ticketIssued = database.GetCollection<TicketIssued>("TicketIssueds");
        _checkInLog = database.GetCollection<CheckInLog>("CheckInLogs");
        _users = database.GetCollection<User>("Users");
        _tickets = database.GetCollection<Ticket>("Tickets");
        _events = database.GetCollection<Event>("Events");
        _attendances = database.GetCollection<Attendance>("Attendances");
        _accounts = database.GetCollection<Account>("Accounts");
        _ticketOrders = database.GetCollection<TicketOrder>("TicketOrders");
        _faceLogs = database.GetCollection<FaceLog>("FaceLogs");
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
    
    public async Task<User?> GetUserByAccountIdAsync(string accountId)
    {
        return await _users.Find(u => u.AccountId.ToString() == accountId).FirstOrDefaultAsync();
    }

    // NEW: Methods for check-in history
    public async Task<(List<TicketIssued> tickets, int totalCount)> GetCheckedInTicketsByEventAsync(string eventId, int pageNumber, int pageSize)
    {
        var filter = Builders<TicketIssued>.Filter.And(
            Builders<TicketIssued>.Filter.Eq(x => x.EventId, eventId),
            Builders<TicketIssued>.Filter.Eq(x => x.Used, true)
        );

        var totalCount = (int)await _ticketIssued.CountDocumentsAsync(filter);
        
        var tickets = await _ticketIssued
            .Find(filter)
            .Sort(Builders<TicketIssued>.Sort.Descending(x => x.CheckedInAt))
            .Skip((pageNumber - 1) * pageSize)
            .Limit(pageSize)
            .ToListAsync();

        return (tickets, totalCount);
    }

    public async Task<CheckInLog?> GetCheckInLogByTicketIssuedIdAsync(string ticketIssuedId)
    {
        var filter = Builders<CheckInLog>.Filter.Eq(x => x.TicketIssuedId, ticketIssuedId);
        return await _checkInLog.Find(filter).FirstOrDefaultAsync();
    }

    public async Task<User?> GetUserByIdAsync(string userId)
    {
        return await _users.Find(u => u.UserId.ToString() == userId).FirstOrDefaultAsync();
    }

    public async Task<Ticket?> GetTicketByIdAsync(string ticketId)
    {
        return await _tickets.Find(t => t.TicketId.ToString() == ticketId).FirstOrDefaultAsync();
    }

    public async Task<Event?> GetEventByIdAsync(string eventId)
    {
        return await _events.Find(e => e.EventId.ToString() == eventId).FirstOrDefaultAsync();
    }

    public async Task<List<Attendance>> GetAttendancesByAccountIdAsync(Guid accountId)
    {
        return await _attendances
            .Find(a => a.AccountId == accountId.ToString())
            .ToListAsync();
    }

    public async Task<Account?> GetAccountByAccountIdAsync(Guid accountId)
    {
        return await _accounts
            .Find(a => a.AccountId == accountId)
            .FirstOrDefaultAsync();
    }

    public async Task<List<AttendanceExportDto>> ExportAttendancesByEventIdAsync(string eventId)
    {
        var pipeline = new List<BsonDocument>
        {
            new BsonDocument("$match", new BsonDocument("eventId", eventId)),
            new BsonDocument("$lookup", new BsonDocument {
                { "from", "Users" },
                { "localField", "accountId" },
                { "foreignField", "accountId" },
                { "as", "userInfo" }
            }),
            new BsonDocument("$unwind", new BsonDocument("path", "$userInfo")),
            new BsonDocument("$lookup", new BsonDocument {
                { "from", "Accounts" },
                { "localField", "accountId" },
                { "foreignField", "_id" },
                { "as", "accountInfo" }
            }),
            new BsonDocument("$unwind", new BsonDocument("path", "$accountInfo")),
            new BsonDocument("$addFields", new BsonDocument("roleOrder",
                new BsonDocument("$switch", new BsonDocument {
                    { "branches", new BsonArray {
                        new BsonDocument {
                            { "case", new BsonDocument("$eq", new BsonArray { "$role", "EventManager" }) },
                            { "then", 1 }
                        },
                        new BsonDocument {
                            { "case", new BsonDocument("$eq", new BsonArray { "$role", "Collaborator" }) },
                            { "then", 2 }
                        },
                        new BsonDocument {
                            { "case", new BsonDocument("$eq", new BsonArray { "$role", "Customer" }) },
                            { "then", 3 }
                        }
                    } },
                    { "default", 99 }
                })
            )),
            new BsonDocument("$sort", new BsonDocument("roleOrder", 1)),
            new BsonDocument("$project", new BsonDocument {
                { "_id", 0 },
                { "FullName", "$userInfo.fullName" },
                { "Email", "$userInfo.email" },
                { "Phone", "$userInfo.phone" },
                { "Role", "$role" },
                { "JoinedAt", "$joinedAt" }
            })
        };
        var result = await _attendances.Aggregate<AttendanceExportDto>(pipeline).ToListAsync();
        for (int i = 0; i < result.Count; i++) result[i].Index = i + 1;
        return result;
    }

    public async Task<List<AttendanceExportDto>> GetAttendancesByEventIdAsync(string eventId)
    {
        var pipeline = new List<BsonDocument>
        {
            new BsonDocument("$match", new BsonDocument("eventId", eventId)),
            new BsonDocument("$lookup", new BsonDocument {
                { "from", "Users" },
                { "localField", "accountId" },
                { "foreignField", "accountId" },
                { "as", "userInfo" }
            }),
            new BsonDocument("$unwind", new BsonDocument("path", "$userInfo")),
            new BsonDocument("$lookup", new BsonDocument {
                { "from", "Accounts" },
                { "localField", "accountId" },
                { "foreignField", "_id" },
                { "as", "accountInfo" }
            }),
            new BsonDocument("$unwind", new BsonDocument("path", "$accountInfo")),
            new BsonDocument("$addFields", new BsonDocument("roleOrder",
                new BsonDocument("$switch", new BsonDocument {
                    { "branches", new BsonArray {
                        new BsonDocument {
                            { "case", new BsonDocument("$eq", new BsonArray { "$role", "EventManager" }) },
                            { "then", 1 }
                        },
                        new BsonDocument {
                            { "case", new BsonDocument("$eq", new BsonArray { "$role", "Collaborator" }) },
                            { "then", 2 }
                        },
                        new BsonDocument {
                            { "case", new BsonDocument("$eq", new BsonArray { "$role", "Customer" }) },
                            { "then", 3 }
                        }
                    } },
                    { "default", 99 }
                })
            )),
            new BsonDocument("$sort", new BsonDocument("roleOrder", 1)),
            new BsonDocument("$project", new BsonDocument {
                { "_id", 0 },
                { "FullName", "$userInfo.fullName" },
                { "Email", "$userInfo.email" },
                { "Phone", "$userInfo.phone" },
                { "Role", "$role" },
                { "JoinedAt", "$joinedAt" }
            })
        };
        var result = await _attendances.Aggregate<AttendanceExportDto>(pipeline).ToListAsync();
        for (int i = 0; i < result.Count; i++) result[i].Index = i + 1;
        return result;
    }

    public async Task<List<CheckInLogExportDto>> ExportCheckInLogsByEventIdAsync(string eventId)
    {
        var ticketIssuedIds = await _ticketIssued.Find(x => x.EventId == eventId).Project(x => x.IssuedId.ToString()).ToListAsync();
        if (ticketIssuedIds.Count == 0) return new List<CheckInLogExportDto>();
        var pipeline = new List<BsonDocument>
        {
            new BsonDocument("$match", new BsonDocument("ticketIssuedId", new BsonDocument("$in", new BsonArray(ticketIssuedIds)))),
            new BsonDocument("$lookup", new BsonDocument {
                { "from", "Users" },
                { "localField", "checkInBy" },
                { "foreignField", "accountId" },
                { "as", "userInfo" }
            }),
            new BsonDocument("$unwind", new BsonDocument("path", "$userInfo")),
            new BsonDocument("$lookup", new BsonDocument {
                { "from", "Accounts" },
                { "localField", "checkInBy" },
                { "foreignField", "_id" },
                { "as", "accountInfo" }
            }),
            new BsonDocument("$unwind", new BsonDocument("path", "$accountInfo")),
            new BsonDocument("$project", new BsonDocument {
                { "_id", 0 },
                { "TicketIssuedId", "$ticketIssuedId" },
                { "FullName", "$userInfo.fullName" },
                { "Username", "$accountInfo.username" },
                { "CheckInMethod", "$checkInMethod" },
                { "CheckInAt", "$checkInAt" }
            })
        };
        var result = await _checkInLog.Aggregate<CheckInLogExportDto>(pipeline).ToListAsync();
        for (int i = 0; i < result.Count; i++) result[i].Index = i + 1;
        return result;
    }
    public async Task<string?> GetCustomerAccountIdFromOrderId(string orderId)
    {
        var ticketOrder = await _ticketOrders
            .Find(Builders<TicketOrder>.Filter.Eq(t => t.OrderId, orderId))
            .FirstOrDefaultAsync();

        if (ticketOrder == null)
            return null;

        var accountId = await _users
            .Find(a => a.UserId.ToString() == ticketOrder.CustomerId)
            .FirstOrDefaultAsync();

        return accountId?.AccountId.ToString() ?? null;
    }
    public async Task<bool> UpdateAttendanceAsync(string eventId, string accountId)
    {
        var attendance = await _attendances
            .Find(x => x.EventId == eventId && x.AccountId == accountId)
            .FirstOrDefaultAsync();

        if (attendance == null)
        {
            return false;
        }

        if (!attendance.CheckedInAt.HasValue)
        {
            var filter = Builders<Attendance>.Filter.Eq(x => x.AttendanceId, attendance.AttendanceId);
            var update = Builders<Attendance>.Update.Set(x => x.CheckedInAt, DateTime.UtcNow);
            var result = await _attendances.UpdateOneAsync(filter, update);
            return result.ModifiedCount > 0;
        }
        else
        {
            var filter = Builders<Attendance>.Filter.Eq(x => x.AttendanceId, attendance.AttendanceId);
            var update = Builders<Attendance>.Update.Set(x => x.CheckedInAt, DateTime.UtcNow);
            var result = await _attendances.UpdateOneAsync(filter, update);
            return result.ModifiedCount > 0;
        }
    }

    public async Task<bool> UpdateFaceLogCheckinStatusAsync(string orderId, bool isCheckin)
    {
        try
        {
            var filter = Builders<FaceLog>.Filter.Eq(x => x.OrderId, orderId);
            var update = Builders<FaceLog>.Update.Set(x => x.IsCheckin, isCheckin);
            var result = await _faceLogs.UpdateOneAsync(filter, update);
            return result.ModifiedCount > 0;
        }
        catch (Exception)
        {
            return false;
        }
    }
} 