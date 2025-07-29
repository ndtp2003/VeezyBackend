using EventService.Application.DTOs.Requests;
using EventService.Application.DTOs.Responses;
using EventService.Application.Common;

namespace EventService.Application.Interfaces
{
    public interface IDiscountCodeService
    {
        Task<ApiResponse<DiscountCodeResponseDto>> CreateDiscountCodeAsync(CreateDiscountCodeDto createDiscountCodeDto, string createdBy);
        Task<ApiResponse<DiscountCodeResponseDto>> GetDiscountCodeByIdAsync(Guid discountId);
        Task<ApiResponse<List<DiscountCodeResponseDto>>> GetDiscountCodesByEventIdAsync(string eventId);
        Task<ApiResponse<DiscountCodeResponseDto>> UpdateDiscountCodeAsync(Guid discountId, UpdateDiscountCodeDto updateDiscountCodeDto, string updatedBy);
        Task<ApiResponse<bool>> DeleteDiscountCodeAsync(Guid discountId, string deletedBy);
        Task<ApiResponse<DiscountValidationResponseDto>> ValidateDiscountCodeAsync(ValidateDiscountCodeDto validateDiscountCodeDto);
        Task<ApiResponse<bool>> UseDiscountCodeAsync(string eventId, string code);
        Task<ApiResponse<List<DiscountCodeResponseDto>>> GetActiveDiscountCodesAsync(string eventId);
        Task<ApiResponse<PaginatedResponseDto<DiscountCodeResponseDto>>> GetAllDiscountCodesAsync(PaginationRequestDto pagination);
        
        // New method with filtering
        Task<ApiResponse<PaginatedResponseDto<DiscountCodeResponseDto>>> GetDiscountCodesWithFilterAsync(DiscountCodeFilterDto filter);
    }
} 