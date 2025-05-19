using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using AutoMapper;
using Data.Mongo;
using Data.Mongo.Entities;
using TicketService.Application.DTOs;
using TicketService.Application.DTOs.Requests;
using TicketService.Application.DTOs.Responses;
using TicketService.Application.Interfaces;
using MongoDB.Driver;
using TicketService.Application.Common;

namespace TicketService.Application.Services
{
    public class TicketService : ITicketService
    {
        private readonly IMongoCollection<Ticket> _tickets;
        private readonly IMapper _mapper;

        public TicketService(MongoDbContext context, IMapper mapper)
        {
            _tickets = context.GetCollection<Ticket>("tickets");
            _mapper = mapper;
        }

        public async Task<ApiResponse<TicketResponse>> GetByIdAsync(string id)
        {
            try
            {
                var ticket = await _tickets.Find(t => t.TicketId.ToString() == id).FirstOrDefaultAsync();
                if (ticket == null)
                    return ApiResponse<TicketResponse>.Fail("Ticket not found");

                var response = _mapper.Map<TicketResponse>(ticket);
                return ApiResponse<TicketResponse>.Succeed(response);
            }
            catch (Exception ex)
            {
                return ApiResponse<TicketResponse>.Fail(ex.Message);
            }
        }

        public async Task<ApiResponse<PaginatedResponseDto<TicketResponse>>> GetAllAsync(PaginationRequestDto pagination)
        {
            try
            {
                var totalItems = await _tickets.CountDocumentsAsync(_ => true);
                var tickets = await _tickets.Find(_ => true)
                    .Skip((pagination.PageNumber - 1) * pagination.PageSize)
                    .Limit(pagination.PageSize)
                    .ToListAsync();

                var response = new PaginatedResponseDto<TicketResponse>(
                    _mapper.Map<List<TicketResponse>>(tickets),
                    pagination.PageNumber,
                    pagination.PageSize,
                    (int)totalItems
                );

                return ApiResponse<PaginatedResponseDto<TicketResponse>>.Succeed(response);
            }
            catch (Exception ex)
            {
                return ApiResponse<PaginatedResponseDto<TicketResponse>>.Fail(ex.Message);
            }
        }

        public async Task<ApiResponse<PaginatedResponseDto<TicketResponse>>> GetByEventIdAsync(string eventId, PaginationRequestDto pagination)
        {
            try
            {
                var totalItems = await _tickets.CountDocumentsAsync(t => t.EventId == eventId);
                var tickets = await _tickets.Find(t => t.EventId == eventId)
                    .Skip((pagination.PageNumber - 1) * pagination.PageSize)
                    .Limit(pagination.PageSize)
                    .ToListAsync();

                var response = new PaginatedResponseDto<TicketResponse>(
                    _mapper.Map<List<TicketResponse>>(tickets),
                    pagination.PageNumber,
                    pagination.PageSize,
                    (int)totalItems
                );

                return ApiResponse<PaginatedResponseDto<TicketResponse>>.Succeed(response);
            }
            catch (Exception ex)
            {
                return ApiResponse<PaginatedResponseDto<TicketResponse>>.Fail(ex.Message);
            }
        }

        public async Task<ApiResponse<TicketResponse>> CreateAsync(CreateTicketRequest request, string creatorId)
        {
            try
            {
                var ticket = new Ticket
                {
                    EventId = request.EventId,
                    TicketName = request.Name,
                    TicketDescription = request.Description,
                    TicketPrice = request.Price,
                    QuantityAvailable = request.Quantity,
                    QuantitySold = 0,
                    StartSellAt = request.SaleStartTime ?? DateTime.UtcNow,
                    EndSellAt = request.SaleEndTime ?? DateTime.UtcNow.AddDays(30),
                    CreatedAt = DateTime.UtcNow
                };

                await _tickets.InsertOneAsync(ticket);
                var response = _mapper.Map<TicketResponse>(ticket);
                return ApiResponse<TicketResponse>.Succeed(response);
            }
            catch (Exception ex)
            {
                return ApiResponse<TicketResponse>.Fail(ex.Message);
            }
        }

        public async Task<ApiResponse<TicketResponse>> UpdateAsync(string id, CreateTicketRequest request)
        {
            try
            {
                var existingTicket = await _tickets.Find(t => t.TicketId.ToString() == id).FirstOrDefaultAsync();
                if (existingTicket == null)
                    return ApiResponse<TicketResponse>.Fail("Ticket not found");

                existingTicket.TicketName = request.Name;
                existingTicket.TicketDescription = request.Description;
                existingTicket.TicketPrice = request.Price;
                existingTicket.QuantityAvailable = request.Quantity;
                existingTicket.StartSellAt = request.SaleStartTime ?? existingTicket.StartSellAt;
                existingTicket.EndSellAt = request.SaleEndTime ?? existingTicket.EndSellAt;
                existingTicket.UpdatedAt = DateTime.UtcNow;

                await _tickets.ReplaceOneAsync(t => t.TicketId.ToString() == id, existingTicket);
                var response = _mapper.Map<TicketResponse>(existingTicket);
                return ApiResponse<TicketResponse>.Succeed(response);
            }
            catch (Exception ex)
            {
                return ApiResponse<TicketResponse>.Fail(ex.Message);
            }
        }

        public async Task<ApiResponse<bool>> DeleteAsync(string id)
        {
            try
            {
                var result = await _tickets.DeleteOneAsync(t => t.TicketId.ToString() == id);
                if (result.DeletedCount == 0)
                    return ApiResponse<bool>.Fail("Ticket not found");

                return ApiResponse<bool>.Succeed(true);
            }
            catch (Exception ex)
            {
                return ApiResponse<bool>.Fail(ex.Message);
            }
        }

        public async Task<ApiResponse<PaginatedResponseDto<TicketResponse>>> SearchTicketsAsync(
            TicketSearchCriteria criteria,
            PaginationRequestDto pagination)
        {
            try
            {
                var builder = Builders<Ticket>.Filter;
                var filter = builder.Empty;

                if (!string.IsNullOrEmpty(criteria.SearchTerm))
                {
                    filter &= builder.Regex(t => t.TicketName, new MongoDB.Bson.BsonRegularExpression(criteria.SearchTerm, "i")) |
                             builder.Regex(t => t.TicketDescription, new MongoDB.Bson.BsonRegularExpression(criteria.SearchTerm, "i"));
                }

                if (!string.IsNullOrEmpty(criteria.EventId))
                {
                    filter &= builder.Eq(t => t.EventId, criteria.EventId);
                }

                if (criteria.MinPrice.HasValue)
                {
                    filter &= builder.Gte(t => t.TicketPrice, criteria.MinPrice.Value);
                }

                if (criteria.MaxPrice.HasValue)
                {
                    filter &= builder.Lte(t => t.TicketPrice, criteria.MaxPrice.Value);
                }

                var totalItems = await _tickets.CountDocumentsAsync(filter);
                var tickets = await _tickets.Find(filter)
                    .Skip((pagination.PageNumber - 1) * pagination.PageSize)
                    .Limit(pagination.PageSize)
                    .ToListAsync();

                var response = new PaginatedResponseDto<TicketResponse>(
                    _mapper.Map<List<TicketResponse>>(tickets),
                    pagination.PageNumber,
                    pagination.PageSize,
                    (int)totalItems
                );

                return ApiResponse<PaginatedResponseDto<TicketResponse>>.Succeed(response);
            }
            catch (Exception ex)
            {
                return ApiResponse<PaginatedResponseDto<TicketResponse>>.Fail(ex.Message);
            }
        }

        public async Task<ApiResponse<TicketResponse>> UpdateStatusAsync(string id, string status)
        {
            try
            {
                var existingTicket = await _tickets.Find(t => t.TicketId.ToString() == id).FirstOrDefaultAsync();
                if (existingTicket == null)
                    return ApiResponse<TicketResponse>.Fail("Ticket not found");

                existingTicket.Status = status;
                existingTicket.UpdatedAt = DateTime.UtcNow;

                await _tickets.ReplaceOneAsync(t => t.TicketId.ToString() == id, existingTicket);
                var response = _mapper.Map<TicketResponse>(existingTicket);
                return ApiResponse<TicketResponse>.Succeed(response);
            }
            catch (Exception ex)
            {
                return ApiResponse<TicketResponse>.Fail(ex.Message);
            }
        }
    }
} 