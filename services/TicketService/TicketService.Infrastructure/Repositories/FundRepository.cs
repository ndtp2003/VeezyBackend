using TicketService.Domain.Models;
using TicketService.Application.Common;
using MongoDB.Driver;
using Data.Mongo.Entities;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using TicketService.Application.Interfaces;
using SharedPref.Enums;

public class FundRepository : IFundRepository
{
    private readonly IMongoCollection<FundTransaction> _fundTransactions;
    private readonly IMongoCollection<User> _users;
    private readonly IMongoCollection<Event> _events;

    public FundRepository(IMongoDatabase database)
    {
        _fundTransactions = database.GetCollection<FundTransaction>("FundTransactions");
        _users = database.GetCollection<User>("Users");
        _events = database.GetCollection<Event>("Events");
    }

    public async Task<PaginatedResponseDto<FundTransaction>> GetWithdrawalsWithFilterAsync(WithdrawalFilterModel filter)
    {
        var builder = Builders<FundTransaction>.Filter;
        // Bắt buộc chỉ lấy transaction loại Payout (withdraw)
        var filterDefinition = builder.Eq(t => t.TransactionType, TransactionType.Payout);

        // Filter by status nếu có
        if (!string.IsNullOrEmpty(filter.TransactionStatus) && Enum.TryParse<TransactionStatus>(filter.TransactionStatus, out var statusEnum))
        {
            filterDefinition = builder.And(filterDefinition, builder.Eq(t => t.TransactionStatus, statusEnum));
        }
        // Filter by min/max amount
        if (filter.MinAmount.HasValue)
        {
            filterDefinition = builder.And(filterDefinition, builder.Gte(t => t.Amount, filter.MinAmount.Value));
        }
        if (filter.MaxAmount.HasValue)
        {
            filterDefinition = builder.And(filterDefinition, builder.Lte(t => t.Amount, filter.MaxAmount.Value));
        }

        // Search term: cần join Users, Events để search theo tên
        List<Guid> matchedInitiatedBy = null;
        List<string> matchedProcessedBy = null;
        List<Guid> matchedEvent = null;
        if (!string.IsNullOrWhiteSpace(filter.SearchTerm))
        {
            var users = await _users.Find(u => u.FullName.ToLower().Contains(filter.SearchTerm.ToLower())).ToListAsync();
            matchedInitiatedBy = users.Select(u => u.UserId).ToList();
            matchedProcessedBy = users.Select(u => u.UserId.ToString()).ToList();
            var events = await _events.Find(e => e.EventName.ToLower().Contains(filter.SearchTerm.ToLower())).ToListAsync();
            matchedEvent = events.Select(e => e.EventId).ToList();
            var orFilters = new List<FilterDefinition<FundTransaction>>();
            if (matchedInitiatedBy.Count > 0)
                orFilters.Add(builder.In(t => t.InitiatedBy, matchedInitiatedBy));
            if (matchedEvent.Count > 0)
                orFilters.Add(builder.In(t => t.EventId, matchedEvent));
            if (orFilters.Count > 0)
                filterDefinition = builder.And(filterDefinition, builder.Or(orFilters));
            else if ((matchedInitiatedBy == null || matchedInitiatedBy.Count == 0) && (matchedEvent == null || matchedEvent.Count == 0) && (matchedProcessedBy == null || matchedProcessedBy.Count == 0))
                filterDefinition = builder.And(filterDefinition, builder.Eq(t => t.TransactionId, Guid.Empty)); // Không match gì
        }

        // Build sort
        var sortDefinition = filter.SortBy?.ToLower() switch
        {
            "createdat" => filter.SortDescending ? Builders<FundTransaction>.Sort.Descending(t => t.CreatedAt) : Builders<FundTransaction>.Sort.Ascending(t => t.CreatedAt),
            "processedat" => filter.SortDescending ? Builders<FundTransaction>.Sort.Descending(t => t.ProcessedAt) : Builders<FundTransaction>.Sort.Ascending(t => t.ProcessedAt),
            "amount" => filter.SortDescending ? Builders<FundTransaction>.Sort.Descending(t => t.Amount) : Builders<FundTransaction>.Sort.Ascending(t => t.Amount),
            "transactionstatus" => filter.SortDescending ? Builders<FundTransaction>.Sort.Descending(t => t.TransactionStatus) : Builders<FundTransaction>.Sort.Ascending(t => t.TransactionStatus),
            _ => Builders<FundTransaction>.Sort.Combine(
                Builders<FundTransaction>.Sort.Ascending(t => t.TransactionStatus),
                Builders<FundTransaction>.Sort.Descending(t => t.CreatedAt),
                Builders<FundTransaction>.Sort.Descending(t => t.ProcessedAt),
                Builders<FundTransaction>.Sort.Descending(t => t.Amount)
            )
        };

        var totalItems = await _fundTransactions.CountDocumentsAsync(filterDefinition);
        var totalPages = (int)System.Math.Ceiling((double)totalItems / filter.PageSize);
        var items = await _fundTransactions.Find(filterDefinition)
            .Sort(sortDefinition)
            .Skip((filter.Page - 1) * filter.PageSize)
            .Limit(filter.PageSize)
            .ToListAsync();
        if (matchedProcessedBy != null && matchedProcessedBy.Count > 0)
            items = items.Where(t => t.ProcessedBy != null && matchedProcessedBy.Contains(t.ProcessedBy)).ToList();
        return new PaginatedResponseDto<FundTransaction>(items, filter.Page, filter.PageSize, (int)totalItems);
    }
} 