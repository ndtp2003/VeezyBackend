using Data.Mongo.Entities;
using EventService.Application.DTOs.Requests;
using EventService.Application.DTOs.Responses;
using EventService.Application.Common;
using EventService.Application.Interfaces;
using EventService.Application.Mappings;
using SharedPref.Enums;

namespace EventService.Infrastructure.Services
{
    public class DiscountCodeService : IDiscountCodeService
    {
        private readonly IDiscountCodeRepository _discountCodeRepository;
        private readonly IEventRepository _eventRepository;

        public DiscountCodeService(IDiscountCodeRepository discountCodeRepository, IEventRepository eventRepository)
        {
            _discountCodeRepository = discountCodeRepository;
            _eventRepository = eventRepository;
        }

        public async Task<ApiResponse<DiscountCodeResponseDto>> CreateDiscountCodeAsync(CreateDiscountCodeDto createDiscountCodeDto, string createdBy)
        {
            try
            {
                // Validate event exists
                var eventExists = await _eventRepository.GetEventByIdAsync(Guid.Parse(createDiscountCodeDto.EventId));
                if (eventExists == null)
                {
                    return ApiResponse<DiscountCodeResponseDto>.Fail(404, "Event not found.");
                }

                // Normalize code to uppercase for consistent checking
                var normalizedCode = createDiscountCodeDto.Code.ToUpper();
                
                // Check if discount code already exists
                if (await _discountCodeRepository.IsDiscountCodeExistsAsync(createDiscountCodeDto.EventId, normalizedCode))
                {
                    return ApiResponse<DiscountCodeResponseDto>.Fail(400, $"Discount code '{normalizedCode}' already exists for this event.");
                }

                // Validate expiry date
                if (createDiscountCodeDto.ExpiredAt <= DateTime.UtcNow)
                {
                    return ApiResponse<DiscountCodeResponseDto>.Fail(400, "Expiry date must be in the future.");
                }

                // Validate discount value based on type
                if (createDiscountCodeDto.DiscountType == DiscountType.Percentage && createDiscountCodeDto.Value > 100)
                {
                    return ApiResponse<DiscountCodeResponseDto>.Fail(400, "Percentage discount cannot exceed 100%.");
                }

                // Validate minimum and maximum constraints
                /*if (createDiscountCodeDto.Minimum.HasValue && createDiscountCodeDto.Maximum.HasValue)
                {
                    if (createDiscountCodeDto.Minimum > createDiscountCodeDto.Maximum)
                    {
                        return ApiResponse<DiscountCodeResponseDto>.Fail(400, "Minimum amount cannot be greater than maximum amount.");
                    }
                }*/

                var discountCode = new DiscountCode
                {
                    DiscountId = Guid.NewGuid(),
                    EventId = createDiscountCodeDto.EventId,
                    Code = normalizedCode,
                    DiscountType = createDiscountCodeDto.DiscountType,
                    Value = createDiscountCodeDto.Value,
                    Minimum = createDiscountCodeDto.Minimum,
                    Maximum = createDiscountCodeDto.Maximum,
                    MaxUsage = createDiscountCodeDto.MaxUsage,
                    UsedCount = 0,
                    ExpiredAt = createDiscountCodeDto.ExpiredAt,
                    CreatedAt = DateTime.UtcNow
                };

                var result = await _discountCodeRepository.CreateDiscountCodeAsync(discountCode);
                return ApiResponse<DiscountCodeResponseDto>.Success(EventMappingProfile.MapToResponseDto(result));
            }
            catch (Exception ex)
            {
                return ApiResponse<DiscountCodeResponseDto>.Fail(500, "An error occurred while creating the discount code.");
            }
        }

        public async Task<ApiResponse<DiscountCodeResponseDto>> GetDiscountCodeByIdAsync(Guid discountId)
        {
            try
            {
                var discountCode = await _discountCodeRepository.GetDiscountCodeByIdAsync(discountId);
                if (discountCode == null)
                {
                    return ApiResponse<DiscountCodeResponseDto>.Fail(404, "Discount code not found.");
                }

                return ApiResponse<DiscountCodeResponseDto>.Success(EventMappingProfile.MapToResponseDto(discountCode));
            }
            catch (Exception ex)
            {
                return ApiResponse<DiscountCodeResponseDto>.Fail(500, "An error occurred while retrieving the discount code.");
            }
        }

        public async Task<ApiResponse<PaginatedResponseDto<DiscountCodeResponseDto>>> GetAllDiscountCodesAsync(PaginationRequestDto pagination)
        {
            try
            {
                var discountCodes = await _discountCodeRepository.GetAllDiscountCodesAsync();
                var paginatedDiscountCodes = PaginateDiscountCodes(discountCodes, pagination);
                return ApiResponse<PaginatedResponseDto<DiscountCodeResponseDto>>.Success(paginatedDiscountCodes);
            }
            catch (Exception ex)
            {
                return ApiResponse<PaginatedResponseDto<DiscountCodeResponseDto>>.Fail(500, "An error occurred while searching events.");
            }
        }

        private PaginatedResponseDto<DiscountCodeResponseDto> PaginateDiscountCodes(List<DiscountCode> discountCodes, PaginationRequestDto pagination)
        {
            var totalItems = discountCodes.Count;
            var totalPages = (int)Math.Ceiling(totalItems / (double)pagination.PageSize);
            var currentPage = pagination.Page;

            var paginatedItems = discountCodes
                .Skip((currentPage - 1) * pagination.PageSize)
                .Take(pagination.PageSize)
                .Select(DiscountCodeMappingProfile.MapToResponseDto)
                .ToList();

            return new PaginatedResponseDto<DiscountCodeResponseDto>
            {
                Items = paginatedItems,
                TotalItems = totalItems,
                TotalPages = totalPages,
                CurrentPage = currentPage,
                HasNextPage = currentPage < totalPages,
                HasPreviousPage = currentPage > 1
            };
        }

        public async Task<ApiResponse<List<DiscountCodeResponseDto>>> GetDiscountCodesByEventIdAsync(string eventId)
        {
            try
            {
                var discountCodes = await _discountCodeRepository.GetDiscountCodesByEventIdAsync(eventId);
                var responseDtos = discountCodes.Select(EventMappingProfile.MapToResponseDto).ToList();
                return ApiResponse<List<DiscountCodeResponseDto>>.Success(responseDtos);
            }
            catch (Exception ex)
            {
                return ApiResponse<List<DiscountCodeResponseDto>>.Fail(500, "An error occurred while retrieving discount codes.");
            }
        }

        public async Task<ApiResponse<DiscountCodeResponseDto>> UpdateDiscountCodeAsync(Guid discountId, UpdateDiscountCodeDto updateDiscountCodeDto, string updatedBy)
        {
            try
            {
                var existingDiscountCode = await _discountCodeRepository.GetDiscountCodeByIdAsync(discountId);
                if (existingDiscountCode == null)
                {
                    return ApiResponse<DiscountCodeResponseDto>.Fail(404, "Discount code not found.");
                }

                // Normalize code to uppercase for consistent checking
                var normalizedCode = updateDiscountCodeDto.Code.ToUpper();
                
                // Check if new code already exists (excluding current discount code)
                if (await _discountCodeRepository.IsDiscountCodeExistsAsync(existingDiscountCode.EventId, normalizedCode, discountId))
                {
                    return ApiResponse<DiscountCodeResponseDto>.Fail(400, $"Discount code '{normalizedCode}' already exists for this event.");
                }

                // Validate expiry date
                if (updateDiscountCodeDto.ExpiredAt <= DateTime.UtcNow)
                {
                    return ApiResponse<DiscountCodeResponseDto>.Fail(400, "Expiry date must be in the future.");
                }

                // Validate discount value based on type
                if (updateDiscountCodeDto.DiscountType == DiscountType.Percentage && updateDiscountCodeDto.Value > 100)
                {
                    return ApiResponse<DiscountCodeResponseDto>.Fail(400, "Percentage discount cannot exceed 100%.");
                }

                // Validate minimum and maximum constraints
                if (updateDiscountCodeDto.Minimum.HasValue && updateDiscountCodeDto.Maximum.HasValue)
                {
                    if (updateDiscountCodeDto.Minimum > updateDiscountCodeDto.Maximum)
                    {
                        return ApiResponse<DiscountCodeResponseDto>.Fail(400, "Minimum amount cannot be greater than maximum amount.");
                    }
                }

                // Update properties
                existingDiscountCode.Code = normalizedCode;
                existingDiscountCode.DiscountType = updateDiscountCodeDto.DiscountType;
                existingDiscountCode.Value = updateDiscountCodeDto.Value;
                existingDiscountCode.Minimum = updateDiscountCodeDto.Minimum;
                existingDiscountCode.Maximum = updateDiscountCodeDto.Maximum;
                existingDiscountCode.MaxUsage = updateDiscountCodeDto.MaxUsage;
                existingDiscountCode.ExpiredAt = updateDiscountCodeDto.ExpiredAt;

                var result = await _discountCodeRepository.UpdateDiscountCodeAsync(existingDiscountCode);
                return ApiResponse<DiscountCodeResponseDto>.Success(EventMappingProfile.MapToResponseDto(result));
            }
            catch (Exception ex)
            {
                return ApiResponse<DiscountCodeResponseDto>.Fail(500, "An error occurred while updating the discount code.");
            }
        }

        public async Task<ApiResponse<bool>> DeleteDiscountCodeAsync(Guid discountId, string deletedBy)
        {
            try
            {
                var discountCode = await _discountCodeRepository.GetDiscountCodeByIdAsync(discountId);
                if (discountCode == null)
                {
                    return ApiResponse<bool>.Fail(404, "Discount code not found.");
                }

                var result = await _discountCodeRepository.DeleteDiscountCodeAsync(discountId);
                return ApiResponse<bool>.Success(result);
            }
            catch (Exception ex)
            {
                return ApiResponse<bool>.Fail(500, "An error occurred while deleting the discount code.");
            }
        }

        public async Task<ApiResponse<DiscountValidationResponseDto>> ValidateDiscountCodeAsync(ValidateDiscountCodeDto validateDiscountCodeDto)
        {
            try
            {
                var discountCode = await _discountCodeRepository.GetDiscountCodeByCodeAsync(validateDiscountCodeDto.EventId, validateDiscountCodeDto.Code.ToUpper());
                
                if (discountCode == null)
                {
                    return ApiResponse<DiscountValidationResponseDto>.Success(new DiscountValidationResponseDto
                    {
                        IsValid = false,
                        Message = "Discount code not found.",
                        DiscountAmount = 0,
                        FinalAmount = validateDiscountCodeDto.OrderAmount
                    });
                }

                // Check if expired
                if (discountCode.ExpiredAt <= DateTime.UtcNow)
                {
                    return ApiResponse<DiscountValidationResponseDto>.Success(new DiscountValidationResponseDto
                    {
                        IsValid = false,
                        Message = "Discount code has expired.",
                        DiscountAmount = 0,
                        FinalAmount = validateDiscountCodeDto.OrderAmount
                    });
                }

                // Check if usage limit reached
                if (discountCode.UsedCount >= discountCode.MaxUsage)
                {
                    return ApiResponse<DiscountValidationResponseDto>.Success(new DiscountValidationResponseDto
                    {
                        IsValid = false,
                        Message = "Discount code usage limit has been reached.",
                        DiscountAmount = 0,
                        FinalAmount = validateDiscountCodeDto.OrderAmount
                    });
                }

                // Check minimum amount requirement
                if (discountCode.Minimum.HasValue && validateDiscountCodeDto.OrderAmount < discountCode.Minimum.Value)
                {
                    return ApiResponse<DiscountValidationResponseDto>.Success(new DiscountValidationResponseDto
                    {
                        IsValid = false,
                        Message = $"Minimum order amount of {discountCode.Minimum.Value:C} is required.",
                        DiscountAmount = 0,
                        FinalAmount = validateDiscountCodeDto.OrderAmount
                    });
                }

                // Calculate discount amount
                decimal discountAmount = 0;
                if (discountCode.DiscountType == DiscountType.Percentage)
                {
                    discountAmount = validateDiscountCodeDto.OrderAmount * (discountCode.Value / 100);
                }
                else // Fixed amount
                {
                    discountAmount = discountCode.Value;
                }

                // Apply maximum discount limit
                if (discountCode.Maximum.HasValue && discountAmount > discountCode.Maximum.Value)
                {
                    discountAmount = discountCode.Maximum.Value;
                }

                // Ensure discount doesn't exceed order amount
                if (discountAmount > validateDiscountCodeDto.OrderAmount)
                {
                    discountAmount = validateDiscountCodeDto.OrderAmount;
                }

                var finalAmount = validateDiscountCodeDto.OrderAmount - discountAmount;

                return ApiResponse<DiscountValidationResponseDto>.Success(new DiscountValidationResponseDto
                {
                    IsValid = true,
                    Message = "Discount code is valid.",
                    DiscountAmount = discountAmount,
                    FinalAmount = finalAmount,
                    DiscountCode = EventMappingProfile.MapToResponseDto(discountCode)
                });
            }
            catch (Exception ex)
            {
                return ApiResponse<DiscountValidationResponseDto>.Fail(500, "An error occurred while validating the discount code.");
            }
        }

        public async Task<ApiResponse<bool>> UseDiscountCodeAsync(string eventId, string code)
        {
            try
            {
                var discountCode = await _discountCodeRepository.GetDiscountCodeByCodeAsync(eventId, code.ToUpper());
                if (discountCode == null)
                {
                    return ApiResponse<bool>.Fail(404, "Discount code not found.");
                }

                // Check if still valid
                if (discountCode.ExpiredAt <= DateTime.UtcNow)
                {
                    return ApiResponse<bool>.Fail(400, "Discount code has expired.");
                }

                if (discountCode.UsedCount >= discountCode.MaxUsage)
                {
                    return ApiResponse<bool>.Fail(400, "Discount code usage limit has been reached.");
                }

                var result = await _discountCodeRepository.IncrementUsageCountAsync(discountCode.DiscountId);
                return ApiResponse<bool>.Success(result);
            }
            catch (Exception ex)
            {
                return ApiResponse<bool>.Fail(500, "An error occurred while using the discount code.");
            }
        }

        public async Task<ApiResponse<List<DiscountCodeResponseDto>>> GetActiveDiscountCodesAsync(string eventId)
        {
            try
            {
                var discountCodes = await _discountCodeRepository.GetActiveDiscountCodesAsync(eventId);
                var responseDtos = discountCodes.Select(EventMappingProfile.MapToResponseDto).ToList();
                return ApiResponse<List<DiscountCodeResponseDto>>.Success(responseDtos);
            }
            catch (Exception ex)
            {
                return ApiResponse<List<DiscountCodeResponseDto>>.Fail(500, "An error occurred while retrieving active discount codes.");
            }
        }
        
        // New method with filtering
        public async Task<ApiResponse<PaginatedResponseDto<DiscountCodeResponseDto>>> GetDiscountCodesWithFilterAsync(DiscountCodeFilterDto filter)
        {
            try
            {
                var paginatedDiscountCodes = await _discountCodeRepository.GetDiscountCodesWithFilterAsync(filter);
                var discountCodeDtos = new List<DiscountCodeResponseDto>();
                foreach (var discountCode in paginatedDiscountCodes.Items)
                {
                    var eventName = await _eventRepository.GetEventNameByIdAsync(discountCode.EventId);
                    var discountCodeDto = DiscountCodeMappingProfile.MapToResponseWithEventNameDto(discountCode, eventName);
                    discountCodeDtos.Add(discountCodeDto);
                }
                
                var result = new PaginatedResponseDto<DiscountCodeResponseDto>
                {
                    Items = discountCodeDtos,
                    TotalItems = paginatedDiscountCodes.TotalItems,
                    TotalPages = paginatedDiscountCodes.TotalPages,
                    CurrentPage = paginatedDiscountCodes.CurrentPage,
                    HasNextPage = paginatedDiscountCodes.HasNextPage,
                    HasPreviousPage = paginatedDiscountCodes.HasPreviousPage
                };
                
                return ApiResponse<PaginatedResponseDto<DiscountCodeResponseDto>>.Success(result);
            }
            catch (Exception ex)
            {
                return ApiResponse<PaginatedResponseDto<DiscountCodeResponseDto>>.Fail(500, "An error occurred while retrieving filtered discount codes.");
            }
        }
    }
} 