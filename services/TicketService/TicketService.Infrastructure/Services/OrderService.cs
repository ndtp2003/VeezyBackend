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
using Microsoft.Extensions.Logging;
using TicketService.Domain.Models;

namespace TicketService.Infrastructure.Services;

public class OrderService : IOrderService
{
    private readonly IOrderRepository _orderRepository;
    private readonly ITicketRepository _ticketRepository;
    private readonly IOrderCleanupService _orderCleanupService;
    private readonly IMapper _mapper;
    private readonly ILogger<OrderService> _logger;

    public OrderService(
        IOrderRepository orderRepository,
        ITicketRepository ticketRepository,
        IOrderCleanupService orderCleanupService,
        IMapper mapper,
        ILogger<OrderService> logger)
    {
        _orderRepository = orderRepository;
        _ticketRepository = ticketRepository;
        _orderCleanupService = orderCleanupService;
        _mapper = mapper;
        _logger = logger;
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

            // ✅ BULK LOADING: Collect all unique IDs first
            var customerIds = orders.Select(x => x.CustomerId).Distinct().ToList();
            var eventIds = orders.Select(x => x.EventId).Distinct().ToList();

            // ✅ BULK LOADING: Get all customers and events in 2 queries instead of N queries
            var customers = await _orderRepository.GetUsersByIdsAsync(customerIds);
            var events = await _orderRepository.GetEventsByIdsAsync(eventIds);

                    // ✅ BULK LOADING: Map orders to responses using in-memory data
        var orderResponses = new List<OrderResponse>();
        foreach (var order in orders)
        {
            var orderResponse = _mapper.Map<OrderResponse>(order);
            
            // ✅ FIX: Parse CustomerId to Guid for direct comparison (avoid .ToString() in LINQ)
            User? customer = null;
            if (Guid.TryParse(order.CustomerId, out var customerGuid))
            {
                customer = customers.FirstOrDefault(x => x.UserId == customerGuid);
            }
            orderResponse.CustomerName = customer?.FullName ?? "Unknown Customer";
            
            // ✅ FIX: Parse EventId to Guid for comparison
            if (Guid.TryParse(order.EventId, out var eventGuid))
            {
                var eventDetail = events.FirstOrDefault(x => x.EventId == eventGuid);
                orderResponse.EventName = eventDetail?.EventName ?? "Unknown Event";
            }
            else
            {
                orderResponse.EventName = "Unknown Event";
            }
            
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

            // ✅ BULK LOADING: Collect all unique IDs first
            var customerIds = orders.Select(x => x.CustomerId).Distinct().ToList();
            var eventIds = orders.Select(x => x.EventId).Distinct().ToList();

            // ✅ BULK LOADING: Get all customers and events in 2 queries instead of N queries
            var customers = await _orderRepository.GetUsersByIdsAsync(customerIds);
            var events = await _orderRepository.GetEventsByIdsAsync(eventIds);

            // ✅ BULK LOADING: Map orders to responses using in-memory data
            var orderResponses = new List<OrderResponse>();
            foreach (var order in orders)
            {
                var orderResponse = _mapper.Map<OrderResponse>(order);
                
                // ✅ FIX: Parse CustomerId to Guid for direct comparison (avoid .ToString() in LINQ)
                User? customer = null;
                if (Guid.TryParse(order.CustomerId, out var customerGuid))
                {
                    customer = customers.FirstOrDefault(x => x.UserId == customerGuid);
                }
                orderResponse.CustomerName = customer?.FullName ?? "Unknown Customer";
                
                // ✅ FIX: Parse EventId to Guid for comparison
                if (Guid.TryParse(order.EventId, out var eventGuid))
                {
                    var eventDetail = events.FirstOrDefault(x => x.EventId == eventGuid);
                    orderResponse.EventName = eventDetail?.EventName ?? "Unknown Event";
                }
                else
                {
                    orderResponse.EventName = "Unknown Event";
                }
                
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

    public async Task<ApiResponse<PaginatedResponseDto<OrderResponse>>> GetByEventIdAsync(string eventId, PaginationRequestDto request)
    {
        try
        {
            var orders = await _orderRepository.GetByEventIdAsync(eventId, request.PageNumber, request.PageSize);
            var totalItems = await _orderRepository.GetTotalCountByEventIdAsync(eventId);

            // ✅ BULK LOADING: Collect all unique IDs first
            var customerIds = orders.Select(x => x.CustomerId).Distinct().ToList();
            var eventIds = orders.Select(x => x.EventId).Distinct().ToList();

            // ✅ BULK LOADING: Get all customers and events in 2 queries instead of N queries
            var customers = await _orderRepository.GetUsersByIdsAsync(customerIds);
            var events = await _orderRepository.GetEventsByIdsAsync(eventIds);

            // ✅ BULK LOADING: Map orders to responses using in-memory data
            var orderResponses = new List<OrderResponse>();
            foreach (var order in orders)
            {
                var orderResponse = _mapper.Map<OrderResponse>(order);
                
                // ✅ FIX: Parse CustomerId to Guid for direct comparison (avoid .ToString() in LINQ)
                User? customer = null;
                if (Guid.TryParse(order.CustomerId, out var customerGuid))
                {
                    customer = customers.FirstOrDefault(x => x.UserId == customerGuid);
                }
                orderResponse.CustomerName = customer?.FullName ?? "Unknown Customer";
                
                // ✅ FIX: Parse EventId to Guid for comparison
                if (Guid.TryParse(order.EventId, out var eventGuid))
                {
                    var eventDetail = events.FirstOrDefault(x => x.EventId == eventGuid);
                    orderResponse.EventName = eventDetail?.EventName ?? "Unknown Event";
                }
                else
                {
                    orderResponse.EventName = "Unknown Event";
                }
                
                orderResponses.Add(orderResponse);
            }

            var response = new PaginatedResponseDto<OrderResponse>(
                orderResponses,
                request.PageNumber,
                request.PageSize,
                (int)totalItems
            );

            return ApiResponse<PaginatedResponseDto<OrderResponse>>.Succeed(response);
        }
        catch (Exception ex)
        {
            return ApiResponse<PaginatedResponseDto<OrderResponse>>.Fail(ex.Message);
        }
    }

    public async Task<ApiResponse<PaginatedResponseDto<OrderResponse>>> GetOrdersWithFilterAsync(OrderFilterDto filter)
    {
        try
        {
            // Map from DTO to Domain Model
            var filterModel = new OrderFilterModel
            {
                SearchTerm = filter.SearchTerm,
                CustomerId = filter.CustomerId,
                EventId = filter.EventId,
                OrderStatus = filter.OrderStatus,
                MinAmount = filter.MinAmount,
                MaxAmount = filter.MaxAmount,
                DiscountCode = filter.DiscountCode,
                Page = filter.Page,
                PageSize = filter.PageSize,
                SortBy = filter.SortBy,
                SortDescending = filter.SortDescending
            };

            var paginatedOrders = await _orderRepository.GetOrdersWithFilterAsync(filterModel);
            
            if (paginatedOrders.Items == null || !paginatedOrders.Items.Any())
            {
                return ApiResponse<PaginatedResponseDto<OrderResponse>>.Succeed(new PaginatedResponseDto<OrderResponse>(
                    new List<OrderResponse>(),
                    filter.Page,
                    filter.PageSize,
                    0
                ));
            }

            // ✅ BULK LOADING: Collect all unique IDs first
            var customerIds = paginatedOrders.Items.Select(x => x.CustomerId).Distinct().ToList();
            var eventIds = paginatedOrders.Items.Select(x => x.EventId).Distinct().ToList();

            // ✅ BULK LOADING: Get all customers and events in 2 queries instead of N queries
            var customers = await _orderRepository.GetUsersByIdsAsync(customerIds);
            var events = await _orderRepository.GetEventsByIdsAsync(eventIds);

            // ✅ BULK LOADING: Map orders to responses using in-memory data
            var orderResponses = new List<OrderResponse>();
            foreach (var order in paginatedOrders.Items)
            {
                var orderResponse = _mapper.Map<OrderResponse>(order);
                
                // ✅ FIX: Parse CustomerId to Guid for direct comparison (avoid .ToString() in LINQ)
                User? customer = null;
                if (Guid.TryParse(order.CustomerId, out var customerGuid))
                {
                    customer = customers.FirstOrDefault(x => x.UserId == customerGuid);
                }
                orderResponse.CustomerName = customer?.FullName ?? "Unknown Customer";
                
                // ✅ FIX: Parse EventId to Guid for comparison
                if (Guid.TryParse(order.EventId, out var eventGuid))
                {
                    var eventDetail = events.FirstOrDefault(x => x.EventId == eventGuid);
                    orderResponse.EventName = eventDetail?.EventName ?? "Unknown Event";
                }
                else
                {
                    orderResponse.EventName = "Unknown Event";
                }
                
                orderResponses.Add(orderResponse);
            }

            var response = new PaginatedResponseDto<OrderResponse>(
                orderResponses,
                paginatedOrders.CurrentPage,
                filter.PageSize,
                paginatedOrders.TotalItems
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
            _logger.LogInformation("Creating order for customer {CustomerId} and event {EventId}", 
                request.CustomerId, request.EventId);

            // ✅ STEP 1: Cleanup expired orders cho event này trước khi tạo order mới
            try 
            {
                var cleanedCount = await _orderCleanupService.CleanupExpiredOrdersByEventAsync(request.EventId);
                if (cleanedCount > 0)
                {
                    _logger.LogInformation("Cleaned up {Count} expired orders for event {EventId}", 
                        cleanedCount, request.EventId);
                }
            }
            catch (Exception cleanupEx)
            {
                _logger.LogWarning(cleanupEx, "Failed to cleanup expired orders for event {EventId}, continuing with order creation", 
                    request.EventId);
                // Continue với order creation vì cleanup failure không nên block user
            }

            // ✅ STEP 2: Validate customer và event
            var customer = await _orderRepository.GetUserByIdAsync(request.CustomerId);
            if (customer == null)
                return ApiResponse<OrderResponse>.Fail($"User {request.CustomerId} does not exist!");

            var eventDetail = await _orderRepository.GetEventByIdAsync(request.EventId);
            if (eventDetail == null)
                return ApiResponse<OrderResponse>.Fail($"Event {request.EventId} does not exist!");

            // ✅ STEP 3: Business validation và process order items
            decimal totalAmount = 0;
            var orderItems = new List<TicketOrderItem>();
            var reservationRequests = new Dictionary<Guid, int>();
           
            // ✅ BUSINESS VALIDATION: Check user purchase limits và discount usage
            _logger.LogInformation("Starting business validation for customer {CustomerId}", request.CustomerId);

            // Validate discount usage first (if provided)
            if (!string.IsNullOrWhiteSpace(request.DiscountCode?.Trim()))
            {
                var existingDiscountOrder = await _orderRepository.GetPaidOrderByUserAndDiscountAsync(
                    request.CustomerId, request.DiscountCode.Trim());
                
                if (existingDiscountOrder != null)
                {
                    _logger.LogWarning("User {CustomerId} already used discount code {DiscountCode} in order {OrderId}", 
                        request.CustomerId, request.DiscountCode, existingDiscountOrder.OrderId);
                    
                    return ApiResponse<OrderResponse>.Fail($"Bạn đã sử dụng mã giảm giá '{request.DiscountCode}' rồi.");
                }
            }

            // Get user's paid orders for this event to check purchase limits
            var userPaidOrders = await _orderRepository.GetPaidOrdersByUserAndEventAsync(request.CustomerId, request.EventId);
            var userPurchaseHistory = new Dictionary<Guid, int>();
            
            foreach (var paidOrder in userPaidOrders)
            {
                foreach (var item in paidOrder.Items)
                {
                    if (Guid.TryParse(item.TicketId, out var ticketId))
                    {
                        userPurchaseHistory[ticketId] = userPurchaseHistory.GetValueOrDefault(ticketId, 0) + item.Quantity;
                    }
                }
            }

            _logger.LogInformation("User {CustomerId} purchase history: {PurchaseHistory}", 
                request.CustomerId, string.Join(", ", userPurchaseHistory.Select(kvp => $"{kvp.Key}:{kvp.Value}").ToList()));

            // Validate each item and collect reservation requests
            foreach (var item in request.Items)
            {
                var ticket = await _ticketRepository.GetByIdAsync(item.TicketId);
                if (ticket == null)
                    return ApiResponse<OrderResponse>.Fail($"Ticket with ID {item.TicketId} not found");

                ticket.MaxTicketsPerOrder ??= 5;

                // ✅ BUSINESS VALIDATION: User Purchase Limit Check
                var currentPurchasedCount = userPurchaseHistory.GetValueOrDefault(ticket.TicketId, 0);
                var totalAfterThisOrder = currentPurchasedCount + item.Quantity;

                if (totalAfterThisOrder > ticket.MaxTicketsPerOrder)
                {
                    var remainingAllowed = ticket.MaxTicketsPerOrder.Value - currentPurchasedCount;
                    _logger.LogWarning("User {CustomerId} exceeded purchase limit for ticket {TicketId}. " +
                        "Already bought: {CurrentCount}, Requesting: {RequestingCount}, Limit: {MaxLimit}", 
                        request.CustomerId, ticket.TicketId, currentPurchasedCount, item.Quantity, ticket.MaxTicketsPerOrder.Value);
                    
                    return ApiResponse<OrderResponse>.Fail($"Bạn chỉ có thể mua tối đa {ticket.MaxTicketsPerOrder} vé loại '{ticket.TicketName}' cho sự kiện này. " +
                        $"Bạn đã mua {currentPurchasedCount} vé, chỉ có thể mua thêm {Math.Max(0, remainingAllowed)} vé.");
                }

                // Basic validation
                if (item.Quantity > ticket.MaxTicketsPerOrder)
                    return ApiResponse<OrderResponse>.Fail($"Cannot order more than {ticket.MaxTicketsPerOrder} tickets for {ticket.TicketName}");

                // Check availability (atomic operation will double-check this)
                if (item.Quantity > ticket.QuantityAvailable)
                    return ApiResponse<OrderResponse>.Fail($"Not enough tickets available for {ticket.TicketName}. Available: {ticket.QuantityAvailable}, Requested: {item.Quantity}");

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

                // Collect reservation requests for atomic operations
                reservationRequests[ticket.TicketId] = item.Quantity;
            }

            _logger.LogInformation("Business validation passed for customer {CustomerId}", request.CustomerId);

            // ✅ ATOMIC RESERVATION: Reserve all tickets atomically with rollback on failure
            _logger.LogInformation("Starting atomic ticket reservation for {Count} ticket types", reservationRequests.Count);
            
            var reservationResults = await _ticketRepository.BulkReserveTicketsAsync(reservationRequests);
            var allReservationsSuccessful = reservationResults.All(r => r.Value);

            if (!allReservationsSuccessful)
            {
                var failedTickets = reservationResults.Where(r => !r.Value).Select(r => r.Key).ToList();
                _logger.LogWarning("Ticket reservation failed for tickets: {FailedTickets}", string.Join(", ", failedTickets));
                
                // Get ticket names for better error message
                var failedTicketNames = new List<string>();
                foreach (var ticketId in failedTickets)
                {
                    var ticket = await _ticketRepository.GetByIdAsync(ticketId.ToString());
                    failedTicketNames.Add(ticket?.TicketName ?? ticketId.ToString());
            }

                return ApiResponse<OrderResponse>.Fail($"Not enough tickets available for: {string.Join(", ", failedTicketNames)}. Please try again.");
            }

            _logger.LogInformation("Successfully reserved tickets for order");

            // ✅ STEP 4: Process discount code (unchanged logic)
            decimal discountAmount = 0;
            string? trimmedCode = request.DiscountCode?.Trim();

            if (!string.IsNullOrWhiteSpace(trimmedCode))
            {
                var discount = await _orderRepository.GetDiscountByCodeAsync(trimmedCode, request.EventId);
                if (discount == null)
                {
                    // ✅ ROLLBACK: Restore tickets if discount validation fails
                    await RollbackTicketReservationsAsync(reservationRequests);
                    return ApiResponse<OrderResponse>.Fail("Invalid or non-existent discount code.");
                }

                if (discount.ExpiredAt < DateTime.UtcNow)
                {
                    await RollbackTicketReservationsAsync(reservationRequests);
                    return ApiResponse<OrderResponse>.Fail("This discount code has expired.");
                }

                if (discount.UsedCount >= discount.MaxUsage)
                {
                    await RollbackTicketReservationsAsync(reservationRequests);
                    return ApiResponse<OrderResponse>.Fail("This discount code has been fully used.");
                }

                if (discount.Minimum.HasValue && totalAmount < discount.Minimum.Value)
                {
                    await RollbackTicketReservationsAsync(reservationRequests);
                    return ApiResponse<OrderResponse>.Fail($"Order total must be at least {discount.Minimum.Value:C} to apply this discount.");
                }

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

            // ✅ STEP 5: Update tickets inventory
            // This step is now handled by the atomic reservation, so we can proceed directly

            // ✅ STEP 6: Create order với 15 phút hold time
            var finalAmount = totalAmount - discountAmount;

            var order = new TicketOrder
            {
                OrderId = GenerateOrderCode(),
                CustomerId = request.CustomerId,
                EventId = request.EventId,
                Items = orderItems,
                DiscountCode = trimmedCode,
                HoldUntil = DateTime.UtcNow.AddMinutes(15), // ✅ 15 phút để thanh toán
                TotalAmount = finalAmount,
                OrderStatus = TicketOrderStatus.Pending,
                CreatedAt = DateTime.UtcNow
            };

            var createdOrder = await _orderRepository.CreateAsync(order);
            var response = _mapper.Map<OrderResponse>(createdOrder);
            
            _logger.LogInformation("Successfully created order {OrderId} with {ItemCount} items, total amount: {TotalAmount}", 
                order.OrderId, order.Items.Count, finalAmount);

            return ApiResponse<OrderResponse>.Succeed(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating order for customer {CustomerId} and event {EventId}", 
                request.CustomerId, request.EventId);
            return ApiResponse<OrderResponse>.Fail(ex.Message);
        }
    }

    private async Task RollbackTicketReservationsAsync(Dictionary<Guid, int> reservationRequests)
    {
        _logger.LogWarning("Rolling back ticket reservations due to order creation failure");
        
        foreach (var reservation in reservationRequests)
        {
            try
            {
                var restored = await _ticketRepository.RestoreTicketsAsync(reservation.Key, reservation.Value);
                if (restored)
                {
                    _logger.LogInformation("Successfully rolled back {Quantity} tickets for ticket {TicketId}", 
                        reservation.Value, reservation.Key);
                }
                else
                {
                    _logger.LogWarning("Failed to rollback tickets for ticket {TicketId} - may have been already processed", 
                        reservation.Key);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error rolling back ticket reservation for {TicketId}", reservation.Key);
            }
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

    public async Task<ApiResponse<string>> GetUserIdByAccountIdAsync(Guid accountId)
    {
        try
        {
            var userId = await _orderRepository.GetUserIdByAccountIdAsync(accountId);
            if (userId == null)
                return ApiResponse<string>.Fail("User not found");
            return ApiResponse<string>.Succeed(userId.ToString());
        }
        catch (Exception ex)
        {
            return ApiResponse<string>.Fail(ex.Message);
        }
    }
} 