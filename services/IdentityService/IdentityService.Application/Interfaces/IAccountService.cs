using IdentityService.Application.DTOs;

namespace IdentityService.Application.Interfaces
{
    public interface IAccountService
    {
        Task<AuthResponseDto> RegisterAsync(RegisterAccountDto registerDto);
        Task<AuthResponseDto> LoginAsync(LoginAccountDto loginDto);
        Task<AccountResponseDto> GetAccountByIdAsync(Guid accountId);
        Task<AccountResponseDto> UpdateAccountAsync(Guid accountId, RegisterAccountDto updateDto);
        Task<bool> ChangePasswordAsync(Guid accountId, ChangePasswordDto changePasswordDto);
        Task<bool> DeactivateAccountAsync(Guid accountId);
        Task<bool> ActivateAccountAsync(Guid accountId);
        Task<bool> LogoutAsync(Guid accountId);
        Task<AuthResponseDto> RefreshTokenAsync(string refreshToken);
        
        // Email verification and password reset
        Task<bool> VerifyEmailAsync(VerifyEmailDto verifyEmailDto);
        Task<bool> ResendVerificationCodeAsync(ResendVerificationDto resendDto);
        Task<bool> ForgotPasswordAsync(ForgotPasswordDto forgotPasswordDto);
        Task<bool> ResetPasswordAsync(ResetPasswordDto resetPasswordDto);
        
        // Admin methods
        Task<AuthResponseDto> CreateAdminAsync(RegisterAccountDto registerDto);
        Task<PaginatedResponseDto<AccountResponseDto>> GetAllAccountsAsync(int page, int pageSize);
        Task<PaginatedResponseDto<AccountResponseDto>> GetAllAdminsAsync(int page, int pageSize);
        Task<PaginatedResponseDto<AccountResponseDto>> GetAllUsersAsync(int page, int pageSize);
        Task<PaginatedResponseDto<AccountResponseDto>> GetAllEventManagersAsync(int page, int pageSize);
        Task<PaginatedResponseDto<AccountResponseDto>> GetAllCollaboratorsAsync(int page, int pageSize);
        Task<PaginatedResponseDto<AccountResponseDto>> GetAllBlockedUsersAsync(int page, int pageSize);
        Task<PaginatedResponseDto<AccountResponseDto>> GetAllInactiveAccountsAsync(int page, int pageSize);
        Task<PaginatedResponseDto<AccountResponseDto>> GetAllOnlineAccountsAsync(int page, int pageSize);
        Task<PaginatedResponseDto<AccountResponseDto>> GetAllOfflineAccountsAsync(int page, int pageSize);
    }
} 