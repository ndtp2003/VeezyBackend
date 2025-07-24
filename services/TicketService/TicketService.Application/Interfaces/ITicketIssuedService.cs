using Microsoft.OpenApi.Models;
using TicketService.Application.Common;
using TicketService.Application.DTOs.Requests;
using TicketService.Application.DTOs.Responses;
using TicketService.Domain.ExportDtos;

namespace TicketService.Application.Interfaces;

public interface ITicketIssuedService
{
    Task<ApiResponse<List<TicketIssuedResponse>>> GenerateTicketsAsync(string orderId);
    Task<ApiResponse<TicketIssuedResponse>> GetByIdAsync(string issuedId);
    Task<ApiResponse<List<TicketIssuedResponse>>> GetByOrderIdAsync(string orderId);
    Task<ApiResponse<List<TicketIssuedResponse>>> GetByEventIdAsync(string eventId);
    Task<ApiResponse<TicketIssuedResponse>> GetByQrCodeAsync(string qrCode);
    Task<ApiResponse<List<TicketIssuedResponse>>> GetByEmailAsync(string email);
    Task<ApiResponse<bool>> CheckinByQrCodeAsync(Guid accountId, string decodedContent);
    Task<ApiResponse<List<TicketIssuedResponse>>> GetCheckinHistoryByEventAsync(string eventId);
    
    // NEW: Methods for mobile check-in features
    Task<ApiResponse<PaginatedResponseDto<CheckInHistoryResponseDto>>> GetCheckinLogHistoryByEventAsync(string eventId, int pageNumber, int pageSize);
    Task<ApiResponse<QrCodeDetailResponseDto>> GetTicketDetailByQrCodeAsync(string qrCode);
    Task<ApiResponse<CheckInByFaceResponse>> CheckInByFaceAsync(Guid accountId, string eventId, string orderId);
    //Task<ApiResponse<CheckInResponse>> CheckInAsync(CheckInRequest request)
    Task<ApiResponse<List<AttendanceResponse>>> MyAttendanceAsync(Guid accountId);
    Task<(List<AttendanceExportDto>, List<CheckInLogExportDto>)> ExportEventAttendanceAndCheckInAsync(string eventId);
    Task<ApiResponse<PaginatedResponseDto<AttendanceExportDto>>> GetAttendancByEventIdAsync(string eventId, PaginationRequestDto pagination);
} 