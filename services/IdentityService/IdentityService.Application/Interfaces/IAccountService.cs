using IdentityService.Application.DTOs.Requests;
using IdentityService.Application.DTOs.Responses;
using IdentityService.Application.Common;

namespace IdentityService.Application.Interfaces
{
    public interface IAccountService
    {
        Task<ApiResponse<AuthResponseDto>> RegisterAsync(RegisterAccountDto registerDto);
        Task<ApiResponse<AuthResponseDto>> RegisterWithFaceAsync(RegisterAccountWithFaceDto registerDto);
        Task<ApiResponse<AuthResponseDto>> LoginAsync(LoginAccountDto loginDto);
        Task<ApiResponse<AuthResponseDto>> LoginByFaceIdAsync(string userId, string? deviceInfo = null, string? ipAddress = null, string? location = null);
        Task<ApiResponse<AuthResponseDto>> LoginMobileAsync(LoginAccountDto loginDto);
        Task<ApiResponse<AuthResponseDto>> LoginByFaceIdMobileAsync(string userId, string? deviceInfo = null, string? ipAddress = null, string? location = null);
        Task<ApiResponse<AccountResponseDto>> GetAccountByIdAsync(Guid accountId);
        Task<ApiResponse<AccountResponseDto>> UpdateAccountAsync(Guid accountId, UpdateProfileDto updateDto);
        Task<ApiResponse<bool>> UpdateFaceAsync(UpdateFaceDto updateDto);
        Task<ApiResponse<bool>> ChangePasswordAsync(Guid accountId, ChangePasswordDto changePasswordDto);
        Task<ApiResponse<bool>> DeactivateAccountAsync(Guid accountId);
        Task<ApiResponse<bool>> ActivateAccountAsync(Guid accountId);
        Task<ApiResponse<bool>> LogoutAsync(Guid accountId);
        Task<ApiResponse<AuthResponseDto>> RefreshTokenAsync(string refreshToken);
        
        // Email verification and password reset
        Task<ApiResponse<bool>> VerifyEmailAsync(VerifyEmailDto verifyEmailDto);
        Task<ApiResponse<bool>> ResendVerificationCodeAsync(ResendVerificationDto resendDto);
        Task<ApiResponse<bool>> ForgotPasswordAsync(ForgotPasswordDto forgotPasswordDto);
        Task<ApiResponse<bool>> ResetPasswordAsync(ResetPasswordDto resetPasswordDto);
        
        // Admin methods
        Task<ApiResponse<AuthResponseDto>> CreateAdminAsync(RegisterAccountDto registerDto);
        Task<ApiResponse<AccountResponseForCollaboratorDto>> CreateCollaboratorAsync(RegisterAccountForCollaboratorDto registerDto);
        Task<ApiResponse<PaginatedResponseDto<AccountResponseDto>>> GetAllAccountsAsync(int page, int pageSize);
        Task<ApiResponse<PaginatedResponseDto<AccountResponseDto>>> GetAllAdminsAsync(int page, int pageSize);
        Task<ApiResponse<PaginatedResponseDto<AccountResponseDto>>> GetAllUsersAsync(int page, int pageSize);
        Task<ApiResponse<PaginatedResponseDto<AccountResponseDto>>> GetAllEventManagersAsync(int page, int pageSize);
        Task<ApiResponse<PaginatedResponseDto<AccountResponseDto>>> GetAllCollaboratorsAsync(int page, int pageSize);
        Task<ApiResponse<PaginatedResponseDto<AccountResponseForCollaboratorDto>>> GetAllCollaboratorsByEventManagerAsync(int page, int pageSize, Guid accountId);
        Task<ApiResponse<PaginatedResponseDto<AccountResponseDto>>> GetAllBlockedUsersAsync(int page, int pageSize);
        Task<ApiResponse<PaginatedResponseDto<AccountResponseDto>>> GetAllInactiveAccountsAsync(int page, int pageSize);
        Task<ApiResponse<PaginatedResponseDto<AccountResponseDto>>> GetAllOnlineAccountsAsync(int page, int pageSize);
        Task<ApiResponse<PaginatedResponseDto<AccountResponseDto>>> GetAllOfflineAccountsAsync(int page, int pageSize);
    }
} 