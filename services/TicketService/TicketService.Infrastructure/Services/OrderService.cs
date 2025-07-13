using AutoMapper;
using Data.Mongo.Entities;
using SharedPref.Enums;
using System.Net.Sockets;
using System.Security.Cryptography;
using TicketService.Application.Common;
using TicketService.Application.DTOs.Requests;
using TicketService.Application.DTOs.Responses;
using TicketService.Application.Interfaces;
using TicketService.Domain.Interfaces;

namespace TicketService.Infrastructure.Services;

public class OrderService : IOrderService
{
    private readonly IOrderRepository _orderRepository;
    private readonly ITicketRepository _ticketRepository;
    private readonly IMapper _mapper;

    public OrderService(
        IOrderRepository orderRepository,
        ITicketRepository ticketRepository,
        IMapper mapper)
    {
        _orderRepository = orderRepository;
        _ticketRepository = ticketRepository;
        _mapper = mapper;
    }

    public async Task<ApiResponse<OrderResponse>> GetByIdAsync(string id)
    {
        try
        {
            var order = await _orderRepository.GetByIdAsync(id);
            if (order == null)
                return ApiResponse<OrderResponse>.Fail("Order not found");

            var response = _mapper.Map<OrderResponse>(order);
            return ApiResponse<OrderResponse>.Succeed(response);
        }
        catch (Exception ex)
        {
            return ApiResponse<OrderResponse>.Fail(ex.Message);
        }
    }

    public async Task<ApiResponse<PaginatedResponseDto<OrderResponse>>> GetAllAsync(PaginationRequestDto request)
    {
        try
        {
            var orders = await _orderRepository.GetAllAsync(request.PageNumber, request.PageSize);
            var totalItems = await _orderRepository.GetTotalCountAsync();

            // Map orders to responses and populate customer and event names
            var orderResponses = new List<OrderResponse>();
            foreach (var order in orders)
            {
                var orderResponse = _mapper.Map<OrderResponse>(order);
                
                // Get customer name
                var customer = await _orderRepository.GetUserByIdAsync(order.CustomerId);
                orderResponse.CustomerName = customer?.FullName ?? "Unknown Customer";
                
                // Get event name
                var eventDetail = await _orderRepository.GetEventByIdAsync(order.EventId);
                orderResponse.EventName = eventDetail?.EventName ?? "Unknown Event";
                
                orderResponses.Add(orderResponse);
            }

            var response = new PaginatedResponseDto<OrderResponse>(
                orderResponses,
                request.PageNumber,
                request.PageSize,
                int.Parse(totalItems.ToString())
            );

            return ApiResponse<PaginatedResponseDto<OrderResponse>>.Succeed(response);
        }
        catch (Exception ex)
        {
            return ApiResponse<PaginatedResponseDto<OrderResponse>>.Fail(ex.Message);
        }
    }

    public async Task<ApiResponse<PaginatedResponseDto<OrderResponse>>> GetByCustomerIdAsync(string customerId, PaginationRequestDto request)
    {
        try
        {
            var orders = await _orderRepository.GetByCustomerIdAsync(customerId, request.PageNumber, request.PageSize);
            var totalItems = await _orderRepository.GetTotalCountByCustomerIdAsync(customerId);

            var response = new PaginatedResponseDto<OrderResponse>(
                _mapper.Map<List<OrderResponse>>(orders),
                request.PageNumber,
                request.PageSize,
                int.Parse(totalItems.ToString())
            );

            return ApiResponse<PaginatedResponseDto<OrderResponse>>.Succeed(response);
        }
        catch (Exception ex)
        {
            return ApiResponse<PaginatedResponseDto<OrderResponse>>.Fail(ex.Message);
        }
    }

    public async Task<ApiResponse<PaginatedResponseDto<OrderResponse>>> GetByEventIdAsync(string eventId, PaginationRequestDto request)
    {
        try
        {
            var orders = await _orderRepository.GetByEventIdAsync(eventId, request.PageNumber, request.PageSize);
            var totalItems = await _orderRepository.GetTotalCountByEventIdAsync(eventId);

            var response = new PaginatedResponseDto<OrderResponse>(
                _mapper.Map<List<OrderResponse>>(orders),
                request.PageNumber,
                request.PageSize,
                int.Parse(totalItems.ToString())
            );

            return ApiResponse<PaginatedResponseDto<OrderResponse>>.Succeed(response);
        }
        catch (Exception ex)
        {
            return ApiResponse<PaginatedResponseDto<OrderResponse>>.Fail(ex.Message);
        }
    }

    /*public async Task<ApiResponse<OrderResponse>> CreateAsync(CreateOrderRequest request)
    {
        try
        {
            var customer = await _orderRepository.GetUserByIdAsync(request.CustomerId);
            if (customer == null)
                return ApiResponse<OrderResponse>.Fail($"User {request.CustomerId} is not exist!");

            var eventDetail = await _orderRepository.GetEventByIdAsync(request.EventId);
            if (eventDetail == null)
                return ApiResponse<OrderResponse>.Fail($"Event {request.EventId} is not exist!");
        
            // Validate tickets and calculate total amount
            decimal totalAmount = 0;
            var orderItems = new List<TicketOrderItem>();

            foreach (var item in request.Items)
            {
                var ticket = await _ticketRepository.GetByIdAsync(item.TicketId);
                if (ticket == null)
                    return ApiResponse<OrderResponse>.Fail($"Ticket with ID {item.TicketId} not found");
                if(ticket.MaxTicketsPerOrder is null or 0)
                    ticket.MaxTicketsPerOrder = 5; // Default value if not set

                if (ticket.MaxTicketsPerOrder < item.Quantity)
                    return ApiResponse<OrderResponse>.Fail($"Cannot order more than {ticket.MaxTicketsPerOrder} tickets for {ticket.TicketName}");
                if (ticket.QuantityAvailable < item.Quantity)
                    return ApiResponse<OrderResponse>.Fail($"Not enough tickets available for {ticket.TicketName}");                                          

                var subtotal = ticket.TicketPrice * item.Quantity;
                totalAmount += subtotal;

                orderItems.Add(new TicketOrderItem
                {
                    TicketId = item.TicketId,
                    TicketName = ticket.TicketName,
                    Quantity = item.Quantity,
                    PricePerTicket = ticket.TicketPrice,
                    Subtotal = subtotal
                });

                // Update ticket quantity
                ticket.QuantityAvailable -= item.Quantity;
                ticket.QuantitySold += item.Quantity;
                await _ticketRepository.UpdateAsync(ticket);
            }

            var order = new TicketOrder
            {
                OrderId = GenerateOrderCode(),
                CustomerId = request.CustomerId, 
                EventId = request.EventId,
                Items = orderItems,
                DiscountCode = request.DiscountCode,
                HoldUntil = DateTime.UtcNow.AddMinutes(15), // Hold for 15 minutes
                TotalAmount = totalAmount,
                OrderStatus = TicketOrderStatus.Pending,
                CreatedAt = DateTime.UtcNow
            };

            var createdOrder = await _orderRepository.CreateAsync(order);
            var response = _mapper.Map<OrderResponse>(createdOrder);
            return ApiResponse<OrderResponse>.Succeed(response);
        }
        catch (Exception ex)
        {
            return ApiResponse<OrderResponse>.Fail(ex.Message);
        }
    }*/
    public async Task<ApiResponse<OrderResponse>> CreateAsync(CreateOrderRequest request)
    {
        try
        {
            var customer = await _orderRepository.GetUserByIdAsync(request.CustomerId);
            if (customer == null)
                return ApiResponse<OrderResponse>.Fail($"User {request.CustomerId} does not exist!");

            var eventDetail = await _orderRepository.GetEventByIdAsync(request.EventId);
            if (eventDetail == null)
                return ApiResponse<OrderResponse>.Fail($"Event {request.EventId} does not exist!");

            decimal totalAmount = 0;
            var orderItems = new List<TicketOrderItem>();
            var ticketsToUpdate = new List<Ticket>();
           
            foreach (var item in request.Items)
            {
                var ticket = await _ticketRepository.GetByIdAsync(item.TicketId);
                if (ticket == null)
                    return ApiResponse<OrderResponse>.Fail($"Ticket with ID {item.TicketId} not found");

                ticket.MaxTicketsPerOrder ??= 5;

                if (item.Quantity > ticket.MaxTicketsPerOrder)
                    return ApiResponse<OrderResponse>.Fail($"Cannot order more than {ticket.MaxTicketsPerOrder} tickets for {ticket.TicketName}");

                if (item.Quantity > ticket.QuantityAvailable)
                    return ApiResponse<OrderResponse>.Fail($"Not enough tickets available for {ticket.TicketName}");

                var subtotal = ticket.TicketPrice * item.Quantity;
                totalAmount += subtotal;

                orderItems.Add(new TicketOrderItem
                {
                    TicketId = item.TicketId,
                    TicketName = ticket.TicketName,
                    Quantity = item.Quantity,
                    PricePerTicket = ticket.TicketPrice,
                    Subtotal = subtotal
                });

                ticket.QuantityAvailable -= item.Quantity;
                ticket.QuantitySold += item.Quantity;
                ticketsToUpdate.Add(ticket);
            }

            decimal discountAmount = 0;
            string? trimmedCode = request.DiscountCode?.Trim();

            if (!string.IsNullOrWhiteSpace(trimmedCode))
            {
                var discount = await _orderRepository.GetDiscountByCodeAsync(trimmedCode, request.EventId);
                if (discount == null)
                    return ApiResponse<OrderResponse>.Fail("Invalid or non-existent discount code.");

                if (discount.ExpiredAt < DateTime.UtcNow)
                    return ApiResponse<OrderResponse>.Fail("This discount code has expired.");

                if (discount.UsedCount >= discount.MaxUsage)
                    return ApiResponse<OrderResponse>.Fail("This discount code has been fully used.");

                if (discount.Minimum.HasValue && totalAmount < discount.Minimum.Value)
                    return ApiResponse<OrderResponse>.Fail($"Order total must be at least {discount.Minimum.Value:C} to apply this discount.");

                switch (discount.DiscountType)
                {
                    case DiscountType.Fixed:
                        discountAmount = discount.Value;
                        break;

                    case DiscountType.Percentage:
                        var rawDiscount = totalAmount * (discount.Value / 100);
                        discountAmount = discount.Maximum.HasValue
                            ? Math.Min(rawDiscount, discount.Maximum.Value)
                            : rawDiscount;
                        break;
                }

                if (discountAmount > totalAmount)
                    discountAmount = totalAmount;

                discount.UsedCount += 1;
                await _orderRepository.UpdateDiscountAsync(discount);
            }

            foreach (var ticket in ticketsToUpdate)
            {
                await _ticketRepository.UpdateAsync(ticket);
            }

            var finalAmount = totalAmount - discountAmount;

            var order = new TicketOrder
            {
                OrderId = GenerateOrderCode(),
                CustomerId = request.CustomerId,
                EventId = request.EventId,
                Items = orderItems,
                DiscountCode = trimmedCode,
                //DiscountAmount = discountAmount,
                HoldUntil = DateTime.UtcNow.AddMinutes(15),
                TotalAmount = finalAmount,
                OrderStatus = TicketOrderStatus.Pending,
                CreatedAt = DateTime.UtcNow
            };

            var createdOrder = await _orderRepository.CreateAsync(order);
            var response = _mapper.Map<OrderResponse>(createdOrder);
            return ApiResponse<OrderResponse>.Succeed(response);
        }
        catch (Exception ex)
        {
            return ApiResponse<OrderResponse>.Fail(ex.Message);
        }
    }


    private string GenerateRandomAlphaNumeric(int length)
    {
        const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789";
        
        // Use cryptographically secure random for better security
        using var rng = RandomNumberGenerator.Create();
        var randomBytes = new byte[length];
        rng.GetBytes(randomBytes);
        
        return new string(randomBytes.Select(b => chars[b % chars.Length]).ToArray());
    }

    private string GenerateOrderCode()
    {
        string prefix = "OI";
        string datePart = DateTime.UtcNow.ToString("yyMMdd");
        string randomPart = GenerateRandomAlphaNumeric(10);
        return prefix + datePart + randomPart;
    }

    public async Task<ApiResponse<OrderResponse>> UpdateStatusAsync(string id, string status)
    {
        try
        {
            var order = await _orderRepository.GetByIdAsync(id);
            if (order == null)
                return ApiResponse<OrderResponse>.Fail("Order not found");

            if (!Enum.TryParse<TicketOrderStatus>(status, out var newStatus))
                return ApiResponse<OrderResponse>.Fail("Invalid status");

            order.OrderStatus = newStatus;
            if (newStatus == TicketOrderStatus.Paid)
                order.PaidAt = DateTime.UtcNow;

            var updatedOrder = await _orderRepository.UpdateAsync(order);
            var response = _mapper.Map<OrderResponse>(updatedOrder);
            return ApiResponse<OrderResponse>.Succeed(response);
        }
        catch (Exception ex)
        {
            return ApiResponse<OrderResponse>.Fail(ex.Message);
        }
    }

    public async Task<ApiResponse<bool>> DeleteAsync(string id)
    {
        try
        {
            var result = await _orderRepository.DeleteAsync(id);
            if (!result)
                return ApiResponse<bool>.Fail("Order not found");

            return ApiResponse<bool>.Succeed(true);
        }
        catch (Exception ex)
        {
            return ApiResponse<bool>.Fail(ex.Message);
        }
    }

    public async Task<ApiResponse<bool>> CreateFaceLogAsync(FaceLogRequest request)
    {
        try
        {
            var order = await _orderRepository.GetByIdAsync(request.OrderId.ToString());
            if (order == null)
                return ApiResponse<bool>.Fail("Order not found");
            var faceLog = new FaceLog
            {
                FaceLogId = Guid.NewGuid(),
                EventId = request.EventId,
                UserId = request.UserId,
                OrderId = request.OrderId,
                FaceEmbedding = request.FaceEmbedding
            };
            await _orderRepository.CreateFaceLogAsync(faceLog);
            return ApiResponse<bool>.Succeed(true);
        }
        catch (Exception ex)
        {
            return ApiResponse<bool>.Fail(ex.Message);
        }
    }
} 