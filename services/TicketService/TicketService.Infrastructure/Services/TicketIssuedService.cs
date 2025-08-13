using Data.Mongo.Entities;
using QRCoder;
using SharedPref.Enums;
using TicketService.Application.Common;
using TicketService.Application.DTOs.Requests;
using TicketService.Application.DTOs.Responses;
using TicketService.Application.Interfaces;
using TicketService.Domain.Interfaces;
using TicketService.Domain.ExportDtos;
using System.Security.Cryptography.X509Certificates;

namespace TicketService.Infrastructure.Services;

public class TicketIssuedService : ITicketIssuedService
{
    private readonly ITicketIssuedRepository _ticketIssuedRepository;
    private readonly IOrderRepository _orderRepository;
    private readonly IStorageService _storageService;
    private readonly IEmailService _emailService;

    public TicketIssuedService(
        ITicketIssuedRepository ticketIssuedRepository,
        IOrderRepository orderRepository,
        IStorageService storageService,
        IEmailService emailService)
    {
        _ticketIssuedRepository = ticketIssuedRepository;
        _orderRepository = orderRepository;
        _storageService = storageService;
        _emailService = emailService;
    }

    public async Task<ApiResponse<List<TicketIssuedResponse>>> GenerateTicketsAsync(string orderId)
    {
        try
        {
            // Get order details
            var order = await _orderRepository.GetByIdAsync(orderId);
            if (order == null || order.OrderStatus != TicketOrderStatus.Paid)
            {
                return ApiResponse<List<TicketIssuedResponse>>.Fail("Order not found");
            }

            // Get customer details
            var customer = await _orderRepository.GetUserByIdAsync(order.CustomerId);
            if (customer == null)
            {
                return ApiResponse<List<TicketIssuedResponse>>.Fail("Customer not found");
            }

            // Check if tickets already exist for this order
            var existingTickets = await _ticketIssuedRepository.GetByOrderIdAsync(orderId);
            if (existingTickets.Any())
            {
                return ApiResponse<List<TicketIssuedResponse>>.Succeed(existingTickets.Select(MapToResponse).ToList());
            }

            var tickets = new List<TicketIssued>();

            // Generate tickets for each item in order
            foreach (var item in order.Items)
            {
                for (int i = 0; i < item.Quantity; i++)
                {
                    var ticketIssued = new TicketIssued
                    {
                        IssuedId = Guid.NewGuid(),
                        TicketOrderId = orderId,
                        TicketId = item.TicketId,
                        EventId = order.EventId,
                        QrCode = GenerateUniqueCode(),
                        Used = false,
                        IssuedToEmail = customer.Email,
                        CreatedAt = DateTime.UtcNow
                    };

                    // Generate QR code
                    var qrCodeBytes = GenerateQrCode(ticketIssued.QrCode);
                    
                    // Upload QR code to Supabase
                    var fileName = $"{ticketIssued.IssuedId}.png";
                    ticketIssued.QrCodeUrl = await _storageService.UploadQrCodeImageAsync(qrCodeBytes, fileName);

                    tickets.Add(ticketIssued);
                }
            }

            // Save tickets to database
            await _ticketIssuedRepository.CreateBulkAsync(tickets);

            // Send email with tickets
            var orderResponse = new OrderResponse
            {
                OrderId = order.OrderId,
                CustomerId = order.CustomerId,
                TotalAmount = order.TotalAmount,
                OrderStatus = order.OrderStatus,
                CreatedAt = order.CreatedAt
            };

            var ticketResponses = tickets.Select(MapToResponse).ToList();
            await _emailService.SendTicketEmailAsync(customer.Email, customer.FullName, orderResponse, ticketResponses);

            return ApiResponse<List<TicketIssuedResponse>>.Succeed(ticketResponses);
        }
        catch (Exception ex)
        {
            return ApiResponse<List<TicketIssuedResponse>>.Fail($"Failed to generate tickets: {ex.Message}");
        }
    }

    public async Task<ApiResponse<TicketIssuedResponse>> GetByIdAsync(string issuedId)
    {
        try
        {
            var ticket = await _ticketIssuedRepository.GetByIdAsync(issuedId);
            if (ticket == null)
            {
                return ApiResponse<TicketIssuedResponse>.Fail("Ticket not found");
            }

            return ApiResponse<TicketIssuedResponse>.Succeed(MapToResponse(ticket));
        }
        catch (Exception ex)
        {
            return ApiResponse<TicketIssuedResponse>.Fail($"Failed to get ticket: {ex.Message}");
        }
    }

    public async Task<ApiResponse<List<TicketIssuedResponse>>> GetByOrderIdAsync(string orderId)
    {
        try
        {
            var tickets = await _ticketIssuedRepository.GetByOrderIdAsync(orderId);
            return ApiResponse<List<TicketIssuedResponse>>.Succeed(tickets.Select(MapToResponse).ToList());
        }
        catch (Exception ex)
        {
            return ApiResponse<List<TicketIssuedResponse>>.Fail($"Failed to get tickets: {ex.Message}");
        }
    }

    public async Task<ApiResponse<List<TicketIssuedResponse>>> GetByEventIdAsync(string eventId)
    {
        try
        {
            var tickets = await _ticketIssuedRepository.GetByEventIdAsync(eventId);
            return ApiResponse<List<TicketIssuedResponse>>.Succeed(tickets.Select(MapToResponse).ToList());
        }
        catch (Exception ex)
        {
            return ApiResponse<List<TicketIssuedResponse>>.Fail($"Failed to get tickets: {ex.Message}");
        }
    }

    public async Task<ApiResponse<TicketIssuedResponse>> GetByQrCodeAsync(string qrCode)
    {
        try
        {
            var ticket = await _ticketIssuedRepository.GetByQrCodeAsync(qrCode);
            if (ticket == null)
            {
                return ApiResponse<TicketIssuedResponse>.Fail("Ticket not found");
            }

            return ApiResponse<TicketIssuedResponse>.Succeed(MapToResponse(ticket));
        }
        catch (Exception ex)
        {
            return ApiResponse<TicketIssuedResponse>.Fail($"Failed to get ticket: {ex.Message}");
        }
    }

    public async Task<ApiResponse<bool>> CheckinByQrCodeAsync(Guid userId, string qrCode)
    {
        try
        {
            var ticket = await _ticketIssuedRepository.GetByQrCodeAsync(qrCode);
            if (ticket == null)
            {
                return ApiResponse<bool>.Fail("TICKET_NOT_FOUND");
            }
            if (ticket.Used is true)
            {
                return ApiResponse<bool>.Fail("TICKET_ALREADY_USED");
            }
            var accountChecker = await _ticketIssuedRepository.GetUserByIdAsync(userId.ToString());
            ticket.Used = true;
            ticket.CheckedInAt = DateTime.UtcNow;
            ticket.CheckedInBy = userId.ToString();
            var updateTicket = await _ticketIssuedRepository.UpdateAsync(ticket);
            if (updateTicket == null)
            {
                return ApiResponse<bool>.Fail("UPDATE_FAILED");
            }
            var checkIn = new CheckInLog
            {
                CheckInLogId = Guid.NewGuid(),
                TicketIssuedId = ticket.IssuedId.ToString(),
                CheckInAt = DateTime.UtcNow,
                CheckInBy = userId.ToString(),
                CheckInMethod = CheckInMethod.QrCode,
            };
            var checkInLog = await _ticketIssuedRepository.CreateCheckInLogAsync(checkIn);
            if (checkInLog == null)
            {
                return ApiResponse<bool>.Fail("LOG_CREATION_FAILED");
            }
            var customerAccountId = await _ticketIssuedRepository.GetCustomerAccountIdFromOrderId(ticket.TicketOrderId);
            var updateAttendanceCustomer = await _ticketIssuedRepository.UpdateAttendanceAsync(ticket.EventId, customerAccountId);
            var updateAttendanceChecker = await _ticketIssuedRepository.UpdateAttendanceAsync(ticket.EventId, accountChecker.AccountId.ToString());

            return ApiResponse<bool>.Succeed(true);
        }
        catch (Exception ex)
        {
            return ApiResponse<bool>.Fail($"CHECKIN_ERROR");
        }
    }

    public async Task<ApiResponse<List<TicketIssuedResponse>>> GetByEmailAsync(string email)
    {
        try
        {
            var tickets = await _ticketIssuedRepository.GetByEmailAsync(email);
            return ApiResponse<List<TicketIssuedResponse>>.Succeed(tickets.Select(MapToResponse).ToList());
        }
        catch (Exception ex)
        {
            return ApiResponse<List<TicketIssuedResponse>>.Fail($"Failed to get tickets: {ex.Message}");
        }
    }

    // NEW: Get check-in history for event
    public async Task<ApiResponse<List<TicketIssuedResponse>>> GetCheckinHistoryByEventAsync(string eventId)
    {
        try
        {
            var tickets = await _ticketIssuedRepository.GetByEventIdAsync(eventId);
            // Only return tickets that have been checked in
            var checkedInTickets = tickets.Where(t => t.Used && t.CheckedInAt.HasValue).ToList();
            return ApiResponse<List<TicketIssuedResponse>>.Succeed(checkedInTickets.Select(MapToResponse).ToList());
        }
        catch (Exception ex)
        {
            return ApiResponse<List<TicketIssuedResponse>>.Fail($"Failed to get check-in history: {ex.Message}");
        }
    }

    // NEW: Get check-in log history with pagination for mobile
    public async Task<ApiResponse<PaginatedResponseDto<CheckInHistoryResponseDto>>> GetCheckinLogHistoryByEventAsync(string eventId, int pageNumber, int pageSize)
    {
        try
        {
            // Validate pagination parameters
            if (pageNumber < 1) pageNumber = 1;
            if (pageSize < 1) pageSize = 10;
            if (pageSize > 100) pageSize = 100;

            var (tickets, totalCount) = await _ticketIssuedRepository.GetCheckedInTicketsByEventAsync(eventId, pageNumber, pageSize);
            
            var checkinHistoryList = new List<CheckInHistoryResponseDto>();

            foreach (var ticket in tickets)
            {
                // Get check-in log
                var checkInLog = await _ticketIssuedRepository.GetCheckInLogByTicketIssuedIdAsync(ticket.IssuedId.ToString());
                
                // Get checker info
                string checkerName = "Unknown";
                if (!string.IsNullOrEmpty(ticket.CheckedInBy))
                {
                    var checker = await _ticketIssuedRepository.GetUserByIdAsync(ticket.CheckedInBy);
                    checkerName = checker?.FullName ?? "Unknown";
                }

                // Get customer info
                string customerName = "Unknown";
                if (!string.IsNullOrEmpty(ticket.TicketOrderId))
                {
                    var order = await _orderRepository.GetByIdAsync(ticket.TicketOrderId);
                    if (order != null)
                    {
                        var customer = await _orderRepository.GetUserByIdAsync(order.CustomerId);
                        customerName = customer?.FullName ?? "Unknown";
                    }
                }

                // Get ticket name
                string ticketName = "Unknown";
                if (!string.IsNullOrEmpty(ticket.TicketId))
                {
                    var ticketInfo = await _ticketIssuedRepository.GetTicketByIdAsync(ticket.TicketId);
                    ticketName = ticketInfo?.TicketName ?? "Unknown";
                }

                // Get event name
                string eventName = "Unknown";
                if (!string.IsNullOrEmpty(ticket.EventId))
                {
                    var eventInfo = await _ticketIssuedRepository.GetEventByIdAsync(ticket.EventId);
                    eventName = eventInfo?.EventName ?? "Unknown";
                }

                var historyItem = new CheckInHistoryResponseDto
                {
                    IssuedId = ticket.IssuedId.ToString(),
                    CheckInLogId = checkInLog?.CheckInLogId ?? Guid.Empty,
                    QrCode = ticket.QrCode,
                    TicketId = ticket.TicketId,
                    EventId = ticket.EventId,
                    CheckedInAt = ticket.CheckedInAt,
                    CheckedInBy = ticket.CheckedInBy,
                    CheckerName = checkerName,
                    TicketName = ticketName,
                    EventName = eventName,
                    CustomerEmail = ticket.IssuedToEmail,
                    CustomerName = customerName,
                    CheckInMethod = checkInLog?.CheckInMethod.ToString() ?? "QrCode",
                    Used = ticket.Used,
                    Status = ticket.Used && ticket.CheckedInAt.HasValue ? "Checked In" : "Not Checked In",
                    CreatedAt = ticket.CreatedAt
                };

                checkinHistoryList.Add(historyItem);
            }

            var paginatedResponse = new PaginatedResponseDto<CheckInHistoryResponseDto>(
                checkinHistoryList,
                pageNumber,
                pageSize,
                totalCount
            );

            return ApiResponse<PaginatedResponseDto<CheckInHistoryResponseDto>>.Succeed(paginatedResponse);
        }
        catch (Exception ex)
        {
            return ApiResponse<PaginatedResponseDto<CheckInHistoryResponseDto>>.Fail($"Failed to get check-in history: {ex.Message}");
        }
    }

    // NEW: Get ticket detail by QR code for mobile
    public async Task<ApiResponse<QrCodeDetailResponseDto>> GetTicketDetailByQrCodeAsync(string qrCode)
    {
        try
        {
            var ticket = await _ticketIssuedRepository.GetByQrCodeAsync(qrCode);
            
            if (ticket == null)
            {
                return ApiResponse<QrCodeDetailResponseDto>.Succeed(new QrCodeDetailResponseDto
                {
                    Status = "Not Found",
                    Message = "QR code does not exist in the system",
                    QrCode = qrCode,
                    IsCheckedIn = false
                });
            }

            // Check if ticket is checked in
            bool isCheckedIn = ticket.Used && ticket.CheckedInAt.HasValue;
            string status = isCheckedIn ? "Checked In" : "Not Checked In";
            string message = isCheckedIn ? "Ticket has been checked in" : "This ticket has not been checked in yet";

            // Get additional information
            string checkerName = "Unknown";
            string ticketName = "Unknown";
            string eventName = "Unknown";
            string customerName = "Unknown";

            // Get checker info (always try to get, not just when checked in)
            if (!string.IsNullOrEmpty(ticket.CheckedInBy))
            {
                var id = ticket.CheckedInBy;
                var checker = await _ticketIssuedRepository.GetUserByIdAsync(id);
                checkerName = checker?.FullName ?? "Unknown";
            }

            // Get ticket name
            if (!string.IsNullOrEmpty(ticket.TicketId))
            {
                var ticketInfo = await _ticketIssuedRepository.GetTicketByIdAsync(ticket.TicketId);
                ticketName = ticketInfo?.TicketName ?? "Unknown";
            }

            // Get event name
            if (!string.IsNullOrEmpty(ticket.EventId))
            {
                var eventInfo = await _ticketIssuedRepository.GetEventByIdAsync(ticket.EventId);
                eventName = eventInfo?.EventName ?? "Unknown";
            }

            // Get customer name from order
            if (!string.IsNullOrEmpty(ticket.TicketOrderId))
            {
                var order = await _orderRepository.GetByIdAsync(ticket.TicketOrderId);
                if (order != null)
                {
                    var customer = await _orderRepository.GetUserByIdAsync(order.CustomerId);
                    customerName = customer?.FullName ?? "Unknown";
                }
            }

            var response = new QrCodeDetailResponseDto
            {
                IssuedId = ticket.IssuedId.ToString(),
                QrCode = ticket.QrCode,
                TicketId = ticket.TicketId,
                EventId = ticket.EventId,
                IsCheckedIn = isCheckedIn,
                CheckedInAt = ticket.CheckedInAt,
                CheckedInBy = ticket.CheckedInBy,
                CheckerName = checkerName,
                TicketName = ticketName,
                EventName = eventName,
                CustomerEmail = ticket.IssuedToEmail,
                CustomerName = customerName,
                Status = status,
                Message = message,
                CreatedAt = ticket.CreatedAt,
                QrCodeUrl = ticket.QrCodeUrl
            };

            return ApiResponse<QrCodeDetailResponseDto>.Succeed(response);
        }
        catch (Exception ex)
        {
            return ApiResponse<QrCodeDetailResponseDto>.Fail($"Failed to get ticket details: {ex.Message}");
        }
    }

    // NEW: Check-in by face recognition
    public async Task<ApiResponse<CheckInByFaceResponse>> CheckInByFaceAsync(Guid userId, string eventId, string orderId)
    {
        try
        {
            // Get all tickets for this order
            var tickets = await _ticketIssuedRepository.GetByOrderIdAsync(orderId);
            if (!tickets.Any())
            {
                return ApiResponse<CheckInByFaceResponse>.Fail("No tickets found for this order");
            }

            // Verify tickets belong to the specified event
            var eventTickets = tickets.Where(t => t.EventId == eventId).ToList();
            if (!eventTickets.Any())
            {
                return ApiResponse<CheckInByFaceResponse>.Fail("No tickets found for this event in the order");
            }

            // Get checker info
            var checker = await _ticketIssuedRepository.GetUserByIdAsync(userId.ToString());
            
            // Get customer info from order
            var order = await _orderRepository.GetByIdAsync(orderId);
            string customerName = "Unknown";
            if (order != null)
            {
                var customer = await _orderRepository.GetUserByIdAsync(order.CustomerId);
                customerName = customer?.FullName ?? "Unknown";
            }

            var checkInDetails = new List<TicketCheckInDetail>();
            int successfulCheckins = 0;
            int alreadyCheckedIn = 0;
            bool hasSuccessfulCheckin = false; // Track if any ticket was successfully checked in

            // Process each ticket
            foreach (var ticket in eventTickets)
            {
                var ticketDetail = new TicketCheckInDetail
                {
                    TicketCode = ticket.QrCode
                };

                // Get ticket type/name
                if (!string.IsNullOrEmpty(ticket.TicketId))
                {
                    var ticketInfo = await _ticketIssuedRepository.GetTicketByIdAsync(ticket.TicketId);
                    ticketDetail.TicketType = ticketInfo?.TicketName ?? "Unknown";
                }

                // Check if ticket is already checked in
                if (ticket.Used)
                {
                    ticketDetail.Status = "already_checked_in";
                    
                    // Get previous check-in details
                    var previousCheckIn = new PreviousCheckInInfo
                    {
                        CheckedInAt = ticket.CheckedInAt,
                        CheckedInBy = ticket.CheckedInBy
                    };

                    // Get previous checker name
                    if (!string.IsNullOrEmpty(ticket.CheckedInBy))
                    {
                        var previousChecker = await _ticketIssuedRepository.GetUserByIdAsync(ticket.CheckedInBy);
                        previousCheckIn.CheckerName = previousChecker?.FullName ?? "Unknown";
                    }

                    // Get previous check-in method from log
                    if (!string.IsNullOrEmpty(ticket.IssuedId.ToString()))
                    {
                        var checkInLog = await _ticketIssuedRepository.GetCheckInLogByTicketIssuedIdAsync(ticket.IssuedId.ToString());
                        previousCheckIn.CheckInMethod = checkInLog?.CheckInMethod.ToString() ?? "Unknown";
                    }

                    ticketDetail.PreviousCheckIn = previousCheckIn;
                    
                    // Enhanced message with previous check-in info
                    var checkInTime = previousCheckIn.CheckedInAt?.ToString("yyyy-MM-dd HH:mm") ?? "Unknown time";
                    var checkerName = previousCheckIn.CheckerName ?? "Unknown";
                    var method = previousCheckIn.CheckInMethod ?? "Unknown";
                    
                    ticketDetail.Message = $"ticket {ticket.QrCode} already checked in at {checkInTime} by {checkerName} via {method}";
                    alreadyCheckedIn++;
                }
                else
                {
                    // Perform check-in
                    try
                    {
                        ticket.Used = true;
                        ticket.CheckedInAt = DateTime.UtcNow;
                        ticket.CheckedInBy = checker?.UserId.ToString();
                        
                        var updateResult = await _ticketIssuedRepository.UpdateAsync(ticket);
                        
                        if (updateResult != null)
                        {
                            // Create check-in log
                            var checkInLog = new CheckInLog
                            {
                                CheckInLogId = Guid.NewGuid(),
                                TicketIssuedId = ticket.IssuedId.ToString(),
                                CheckInAt = DateTime.UtcNow,
                                CheckInBy = checker?.UserId.ToString() ?? userId.ToString(),
                                CheckInMethod = CheckInMethod.FaceRecognition,
                            };
                            
                            await _ticketIssuedRepository.CreateCheckInLogAsync(checkInLog);

                            var customerAccountId = await _ticketIssuedRepository.GetCustomerAccountIdFromOrderId(ticket.TicketOrderId);
                            var updateAttendanceCustomer = await _ticketIssuedRepository.UpdateAttendanceAsync(ticket.EventId, customerAccountId);
                            var updateAttendanceChecker = await _ticketIssuedRepository.UpdateAttendanceAsync(ticket.EventId, checker.AccountId.ToString());

                            ticketDetail.Status = "success";
                            ticketDetail.Message = $"ticket {ticket.QrCode} checkin success";
                            successfulCheckins++;
                            hasSuccessfulCheckin = true; // Mark that we had at least one successful check-in
                        }
                        else
                        {
                            ticketDetail.Status = "failed";
                            ticketDetail.Message = $"ticket {ticket.QrCode} checkin failed";
                        }
                    }
                    catch (Exception ex)
                    {
                        ticketDetail.Status = "failed";
                        ticketDetail.Message = $"ticket {ticket.QrCode} checkin failed";
                    }
                }

                checkInDetails.Add(ticketDetail);
            }

            // Update FaceLog isCheckin status if any ticket was successfully checked in
            if (hasSuccessfulCheckin)
            {
                await _ticketIssuedRepository.UpdateFaceLogCheckinStatusAsync(orderId, true);
            }

            var response = new CheckInByFaceResponse
            {
                OrderId = orderId,
                EventId = eventId,
                CustomerName = customerName,
                TotalTickets = eventTickets.Count,
                SuccessfulCheckins = successfulCheckins,
                AlreadyCheckedIn = alreadyCheckedIn,
                CheckinDetails = checkInDetails
            };

            return ApiResponse<CheckInByFaceResponse>.Succeed(response, "Face check-in completed");
        }
        catch (Exception ex)
        {
            return ApiResponse<CheckInByFaceResponse>.Fail($"Face check-in failed: {ex.Message}");
        }
    }

    public async Task<(List<AttendanceExportDto>, List<CheckInLogExportDto>)> ExportEventAttendanceAndCheckInAsync(string eventId)
    {
        var attendances = await _ticketIssuedRepository.ExportAttendancesByEventIdAsync(eventId);
        var checkInLogs = await _ticketIssuedRepository.ExportCheckInLogsByEventIdAsync(eventId);
        return (attendances, checkInLogs);
    }

    private string GenerateUniqueCode()
    {
        // Improved: 12 characters with timestamp for better uniqueness
        // Format: VZ-{8-char-timestamp}{4-char-random}
        var timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString("X8");
        var randomPart = Guid.NewGuid().ToString("N").Substring(0, 4);
        return $"VZ-{timestamp}{randomPart}".ToUpper();
    }

    private byte[] GenerateQrCode(string content)
    {
        using var qrGenerator = new QRCodeGenerator();
        using var qrCodeData = qrGenerator.CreateQrCode(content, QRCodeGenerator.ECCLevel.Q);
        using var qrCode = new PngByteQRCode(qrCodeData);
        return qrCode.GetGraphic(20);
    }

    private static TicketIssuedResponse MapToResponse(TicketIssued ticket)
    {
        return new TicketIssuedResponse
        {
            IssuedId = ticket.IssuedId.ToString(),
            TicketOrderId = ticket.TicketOrderId,
            TicketId = ticket.TicketId,
            EventId = ticket.EventId,
            QrCode = ticket.QrCode,
            QrCodeUrl = ticket.QrCodeUrl,
            Used = ticket.Used,
            CheckedInAt = ticket.CheckedInAt,
            CheckedInBy = ticket.CheckedInBy,
            FaceImageUrl = ticket.FaceImageUrl,
            IssuedToEmail = ticket.IssuedToEmail,
            CreatedAt = ticket.CreatedAt
        };
    }

    public async Task<ApiResponse<List<AttendanceResponse>>> MyAttendanceAsync(Guid accountId)
    {
        try
        {
            var user = await _ticketIssuedRepository.GetUserByAccountIdAsync(accountId.ToString());
            if (user == null)
            {
                return ApiResponse<List<AttendanceResponse>>.Fail("User not found");
            }
            var account = await _ticketIssuedRepository.GetAccountByAccountIdAsync(accountId);
            if (account == null)
            {
                return ApiResponse<List<AttendanceResponse>>.Fail("Account not found");
            }
            var attendaces = await _ticketIssuedRepository.GetAttendancesByAccountIdAsync(accountId);
            var attendanceList = new List<AttendanceResponse>();
            foreach (var attendance in attendaces)
            {
                var eventInfo = await _ticketIssuedRepository.GetEventByIdAsync(attendance.EventId);
                if (eventInfo != null)
                {
                    attendanceList.Add(new AttendanceResponse
                    {
                        AttendanceId = attendance.AttendanceId,
                        EventId = attendance.EventId,
                        EventName = eventInfo.EventName,
                        AccountId = attendance.AccountId,
                        FullName = user.FullName,
                        Role = account.Role,
                        JoinedAt = attendance.JoinedAt,
                        CheckedInAt = attendance.CheckedInAt,
                        UserId = user.UserId.ToString()
                    });
                }
            }
            return ApiResponse<List<AttendanceResponse>>.Succeed(attendanceList);
        }
        catch (Exception ex)
        {
            return ApiResponse<List<AttendanceResponse>>.Fail($"Failed to get attendance: {ex.Message}");
        }
    }

    public async Task<ApiResponse<PaginatedResponseDto<AttendanceExportDto>>> GetAttendancByEventIdAsync(string eventId, PaginationRequestDto pagination)
    {
        var attendances = await _ticketIssuedRepository.GetAttendancesByEventIdAsync(eventId);
        var paginatedAttendances = new PaginatedResponseDto<AttendanceExportDto>(
            attendances.Skip((pagination.PageNumber - 1) * pagination.PageSize).Take(pagination.PageSize).ToList(),
            pagination.PageNumber,
            pagination.PageSize,
            attendances.Count
        );
        return ApiResponse<PaginatedResponseDto<AttendanceExportDto>>.Succeed(paginatedAttendances);
    }
} 