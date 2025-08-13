using AutoMapper;
using Data.Mongo.Entities;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using TicketService.Application.Common;
using TicketService.Application.DTOs.Requests;
using TicketService.Application.DTOs.Responses;
using TicketService.Application.Interfaces;
using TicketService.Domain.Interfaces;

namespace TicketService.Infrastructure.Services
{
    public class TicketService : ITicketService
    {
        private readonly ITicketRepository _ticketRepository;
        private readonly IMapper _mapper;

        public TicketService(ITicketRepository ticketRepository, IMapper mapper)
        {
            _ticketRepository = ticketRepository;
            _mapper = mapper;
        }

        public async Task<ApiResponse<TicketResponse>> GetByIdAsync(string id)
        {
            try
            {
                var ticket = await _ticketRepository.GetByIdAsync(id);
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
        public async Task<string> GetTicketNameAsync(string id)
        {
            var ticketName = await _ticketRepository.GetTicketNameAsync(id);
            if (string.IsNullOrEmpty(ticketName))
            {
                return "None";
            }
            return ticketName;
        }

        public async Task<string> GetEventNameAsync(string id)
        {
            var eventName = await _ticketRepository.GetEventNameAsync(id);
            if (string.IsNullOrEmpty(eventName))
            {
                return "None";
            }
            return eventName;
        }

        public async Task<ApiResponse<PaginatedResponseDto<TicketResponse>>> GetAllAsync(PaginationRequestDto request)
        {
            try
            {
                var tickets = await _ticketRepository.GetAllAsync(request.PageNumber, request.PageSize);
                var totalItems = await _ticketRepository.GetTotalCountAsync();

                var response = new PaginatedResponseDto<TicketResponse>(
                    _mapper.Map<List<TicketResponse>>(tickets),
                    request.PageNumber,
                    request.PageSize,
                    totalItems
                );

                return ApiResponse<PaginatedResponseDto<TicketResponse>>.Succeed(response);
            }
            catch (Exception ex)
            {
                return ApiResponse<PaginatedResponseDto<TicketResponse>>.Fail(ex.Message);
            }
        }

        public async Task<ApiResponse<PaginatedResponseDto<TicketResponse>>> GetByEventIdAsync(string eventId, PaginationRequestDto request)
        {
            try
            {
                var eventTickets = await _ticketRepository.GetEventByIdAsync(eventId);
                if (eventTickets == null)
                    return ApiResponse<PaginatedResponseDto<TicketResponse>>.Fail("Event not found");
                var tickets = await _ticketRepository.GetByEventIdAsync(eventId, request.PageNumber, request.PageSize);
                var totalItems = await _ticketRepository.GetTotalCountByEventIdAsync(eventId);

                var response = new PaginatedResponseDto<TicketResponse>(
                    _mapper.Map<List<TicketResponse>>(tickets),
                    request.PageNumber,
                    request.PageSize,
                    totalItems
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
                var eventDetails = await _ticketRepository.GetEventByIdAsync(request.EventId);
                if (eventDetails == null)
                {
                    return ApiResponse<TicketResponse>.Fail("Event not found");
                }
                // Check if event can sell paid tickets
                if (request.Price > 0 && !eventDetails.CanSellPaidTickets())
                {
                    var missingFields = eventDetails.GetMissingBankInfoFields();
                    return ApiResponse<TicketResponse>.Fail(
                        $"You must provide complete bank account information to sell paid tickets. Missing: {string.Join(", ", missingFields)}");
                }
                if (request.Price > 0 && request.Price < 10000)
                {
                    return ApiResponse<TicketResponse>.Fail("Ticket price must be at least 10,000 VND for paid tickets.");
                }
                var ticket = new Ticket
                {
                    EventId = request.EventId,
                    TicketName = request.Name,
                    TicketDescription = request.Description,
                    TicketPrice = request.Price,
                    QuantityAvailable = request.Quantity,
                    QuantitySold = 0,
                    MaxTicketsPerOrder = request.MaxTicketsPerOrder ?? 5,
                    StartSellAt = request.SaleStartTime ?? DateTime.UtcNow,
                    EndSellAt = request.SaleEndTime ?? DateTime.UtcNow.AddDays(30),
                    Status = true,
                    CreatedAt = DateTime.UtcNow
                };
                // Nếu muốn lưu creatorId thì thêm trường vào entity Ticket
                var createdTicket = await _ticketRepository.CreateAsync(ticket);
                var response = _mapper.Map<TicketResponse>(createdTicket);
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
                var existingTicket = await _ticketRepository.GetByIdAsync(id);
                if (existingTicket == null)
                    return ApiResponse<TicketResponse>.Fail("Ticket not found");

                var eventDetails = await _ticketRepository.GetEventByIdAsync(request.EventId);
                if (eventDetails == null)
                {
                    return ApiResponse<TicketResponse>.Fail("Event not found");
                }
                if (request.Price > 0 && !eventDetails.CanSellPaidTickets())
                {
                    var missingFields = eventDetails.GetMissingBankInfoFields();
                    return ApiResponse<TicketResponse>.Fail(
                        $"You must provide complete bank account information to sell paid tickets. Missing: {string.Join(", ", missingFields)}");
                }
                if (request.Price > 0 && request.Price < 10000)
                {
                    return ApiResponse<TicketResponse>.Fail("Ticket price must be at least 10,000 VND for paid tickets.");
                }

                existingTicket.TicketName = request.Name;
                existingTicket.TicketDescription = request.Description;
                existingTicket.TicketPrice = request.Price;
                existingTicket.QuantityAvailable = request.Quantity;
                existingTicket.StartSellAt = request.SaleStartTime ?? existingTicket.StartSellAt;
                existingTicket.EndSellAt = request.SaleEndTime ?? existingTicket.EndSellAt;
                existingTicket.UpdatedAt = DateTime.UtcNow;
                existingTicket.MaxTicketsPerOrder = request.MaxTicketsPerOrder ?? existingTicket.MaxTicketsPerOrder;

                var updatedTicket = await _ticketRepository.UpdateAsync(existingTicket);
                var response = _mapper.Map<TicketResponse>(updatedTicket);
                return ApiResponse<TicketResponse>.Succeed(response);
            }
            catch (Exception ex)
            {
                return ApiResponse<TicketResponse>.Fail(ex.Message);
            }
        }

        public async Task<ApiResponse<TicketResponse>> UpdateStatusAsync(string id, bool status)
        {
            try
            {
                var existingTicket = await _ticketRepository.GetByIdAsync(id);
                if (existingTicket == null)
                    return ApiResponse<TicketResponse>.Fail("Ticket not found");

                existingTicket.Status = status;
                existingTicket.UpdatedAt = DateTime.UtcNow;

                var updatedTicket = await _ticketRepository.UpdateAsync(existingTicket);
                var response = _mapper.Map<TicketResponse>(updatedTicket);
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
                var result = await _ticketRepository.DeleteAsync(id);
                if (!result)
                    return ApiResponse<bool>.Fail("Ticket not found");

                return ApiResponse<bool>.Succeed(true);
            }
            catch (Exception ex)
            {
                return ApiResponse<bool>.Fail(ex.Message);
            }
        }

        public async Task<ApiResponse<PaginatedResponseDto<TicketResponse>>> SearchTicketsAsync(TicketSearchCriteria criteria, PaginationRequestDto pagination)
        {
            try
            {
                var tickets = await _ticketRepository.SearchAsync(
                    criteria.SearchTerm,
                    criteria.EventId,
                    criteria.MinPrice,
                    criteria.MaxPrice,
                    pagination.PageNumber,
                    pagination.PageSize
                );
                // Nếu muốn filter thêm các trường khác thì bổ sung ở repository
                var totalItems = await _ticketRepository.GetTotalCountAsync();

                var response = new PaginatedResponseDto<TicketResponse>(
                    _mapper.Map<List<TicketResponse>>(tickets),
                    pagination.PageNumber,
                    pagination.PageSize,
                    totalItems
                );

                return ApiResponse<PaginatedResponseDto<TicketResponse>>.Succeed(response);
            }
            catch (Exception ex)
            {
                return ApiResponse<PaginatedResponseDto<TicketResponse>>.Fail(ex.Message);
            }
        }
    }
} 