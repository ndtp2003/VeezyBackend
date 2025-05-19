using System.Threading.Tasks;
using TicketService.Application.DTOs.Requests;
using TicketService.Application.DTOs.Responses;
using TicketService.Application.Common;

namespace TicketService.Application.Interfaces
{
    public interface ITicketService
    {
        Task<ApiResponse<TicketResponse>> GetByIdAsync(string id);
        Task<ApiResponse<PaginatedResponseDto<TicketResponse>>> GetAllAsync(PaginationRequestDto pagination);
        Task<ApiResponse<PaginatedResponseDto<TicketResponse>>> GetByEventIdAsync(string eventId, PaginationRequestDto pagination);
        Task<ApiResponse<TicketResponse>> CreateAsync(CreateTicketRequest request, string creatorId);
        Task<ApiResponse<TicketResponse>> UpdateAsync(string id, CreateTicketRequest request);
        Task<ApiResponse<bool>> DeleteAsync(string id);
        Task<ApiResponse<TicketResponse>> UpdateStatusAsync(string id, string status);
        Task<ApiResponse<PaginatedResponseDto<TicketResponse>>> SearchTicketsAsync(TicketSearchCriteria criteria, PaginationRequestDto pagination);
    }
} 