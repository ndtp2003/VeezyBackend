using IdentityService.Application.DTOs;
using IdentityService.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace IdentityService.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AccountController : ControllerBase
    {
        private readonly IAccountService _accountService;

        public AccountController(IAccountService accountService)
        {
            _accountService = accountService;
        }

        [HttpPost("register")]
        public async Task<ActionResult<ApiResponse<AuthResponseDto>>> Register(RegisterAccountDto registerDto)
        {
            try
            {
                var result = await _accountService.RegisterAsync(registerDto);
                return Ok(ApiResponse<AuthResponseDto>.Success(result));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponse<AuthResponseDto>.Fail(400, ex.Message));
            }
        }

        [HttpPost("create-admin")]
        //[Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponse<AuthResponseDto>>> CreateAdmin(RegisterAccountDto registerDto)
        {
            try
            {
                var result = await _accountService.CreateAdminAsync(registerDto);
                return Ok(ApiResponse<AuthResponseDto>.Success(result));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponse<AuthResponseDto>.Fail(400, ex.Message));
            }
        }

        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponse<PaginatedResponseDto<AccountResponseDto>>>> GetAllAccounts([FromQuery] PaginationRequestDto request)
        {
            try
            {
                var result = await _accountService.GetAllAccountsAsync(request.Page, request.PageSize);
                return Ok(ApiResponse<PaginatedResponseDto<AccountResponseDto>>.Success(result));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponse<PaginatedResponseDto<AccountResponseDto>>.Fail(400, ex.Message));
            }
        }

        [HttpGet("admins")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponse<PaginatedResponseDto<AccountResponseDto>>>> GetAllAdmins([FromQuery] PaginationRequestDto request)
        {
            try
            {
                var result = await _accountService.GetAllAdminsAsync(request.Page, request.PageSize);
                return Ok(ApiResponse<PaginatedResponseDto<AccountResponseDto>>.Success(result));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponse<PaginatedResponseDto<AccountResponseDto>>.Fail(400, ex.Message));
            }
        }

        [HttpGet("{accountId}")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponse<AccountResponseDto>>> GetAccountById(Guid accountId)
        {
            try
            {
                var result = await _accountService.GetAccountByIdAsync(accountId);
                return Ok(ApiResponse<AccountResponseDto>.Success(result));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponse<AccountResponseDto>.Fail(400, ex.Message));
            }
        }

        [HttpPost("login")]
        public async Task<ActionResult<ApiResponse<AuthResponseDto>>> Login(LoginAccountDto loginDto)
        {
            try
            {
                var result = await _accountService.LoginAsync(loginDto);
                return Ok(ApiResponse<AuthResponseDto>.Success(result));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponse<AuthResponseDto>.Fail(400, ex.Message));
            }
        }

        [HttpGet("profile")]
        [Authorize]
        public async Task<ActionResult<ApiResponse<AccountResponseDto>>> GetProfile()
        {
            try
            {
                var subClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(subClaim))
                {
                    return BadRequest(ApiResponse<AccountResponseDto>.Fail(400, "Invalid token: missing sub claim"));
                }

                if (!Guid.TryParse(subClaim, out Guid accountId))
                {
                    return BadRequest(ApiResponse<AccountResponseDto>.Fail(400, "Invalid token: sub claim is not a valid GUID"));
                }

                var account = await _accountService.GetAccountByIdAsync(accountId);
                return Ok(ApiResponse<AccountResponseDto>.Success(account));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponse<AccountResponseDto>.Fail(400, ex.Message));
            }
        }

        [Authorize]
        [HttpPut("profile")]
        public async Task<ActionResult<ApiResponse<AccountResponseDto>>> UpdateProfile(RegisterAccountDto updateDto)
        {
            try
            {
                var accountId = Guid.Parse(User.FindFirst("sub")?.Value!);
                var result = await _accountService.UpdateAccountAsync(accountId, updateDto);
                return Ok(ApiResponse<AccountResponseDto>.Success(result));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponse<AccountResponseDto>.Fail(400, ex.Message));
            }
        }

        [Authorize]
        [HttpPost("change-password")]
        public async Task<ActionResult<ApiResponse<bool>>> ChangePassword(ChangePasswordDto changePasswordDto)
        {
            try
            {
                var accountId = Guid.Parse(User.FindFirst("sub")?.Value!);
                var result = await _accountService.ChangePasswordAsync(accountId, changePasswordDto);
                return Ok(ApiResponse<bool>.Success(result));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponse<bool>.Fail(400, ex.Message));
            }
        }

        [Authorize]
        [HttpPost("logout")]
        public async Task<ActionResult<ApiResponse<bool>>> Logout()
        {
            try
            {
                var subClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(subClaim))
                {
                    return BadRequest(ApiResponse<bool>.Fail(400, "Invalid token: missing sub claim"));
                }

                if (!Guid.TryParse(subClaim, out Guid accountId))
                {
                    return BadRequest(ApiResponse<bool>.Fail(400, "Invalid token: sub claim is not a valid GUID"));
                }

                var result = await _accountService.LogoutAsync(accountId);
                return Ok(ApiResponse<bool>.Success(result));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponse<bool>.Fail(400, ex.Message));
            }
        }

        [HttpPost("refresh-token")]
        public async Task<ActionResult<ApiResponse<AuthResponseDto>>> RefreshToken([FromBody] string refreshToken)
        {
            try
            {
                var result = await _accountService.RefreshTokenAsync(refreshToken);
                return Ok(ApiResponse<AuthResponseDto>.Success(result));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponse<AuthResponseDto>.Fail(400, ex.Message));
            }
        }

        [Authorize(Roles = "Admin")]
        [HttpPost("{accountId}/deactivate")]
        public async Task<ActionResult<ApiResponse<bool>>> DeactivateAccount(Guid accountId)
        {
            try
            {
                var result = await _accountService.DeactivateAccountAsync(accountId);
                return Ok(ApiResponse<bool>.Success(result));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponse<bool>.Fail(400, ex.Message));
            }
        }

        [Authorize(Roles = "Admin")]
        [HttpPost("{accountId}/activate")]
        public async Task<ActionResult<ApiResponse<bool>>> ActivateAccount(Guid accountId)
        {
            try
            {
                var result = await _accountService.ActivateAccountAsync(accountId);
                return Ok(ApiResponse<bool>.Success(result));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponse<bool>.Fail(400, ex.Message));
            }
        }

        [HttpGet("blocked")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponse<PaginatedResponseDto<AccountResponseDto>>>> GetAllBlockedUsers([FromQuery] PaginationRequestDto request)
        {
            try
            {
                var result = await _accountService.GetAllBlockedUsersAsync(request.Page, request.PageSize);
                return Ok(ApiResponse<PaginatedResponseDto<AccountResponseDto>>.Success(result));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponse<PaginatedResponseDto<AccountResponseDto>>.Fail(400, ex.Message));
            }
        }

        [HttpGet("inactive")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponse<PaginatedResponseDto<AccountResponseDto>>>> GetAllInactiveAccounts([FromQuery] PaginationRequestDto request)
        {
            try
            {
                var result = await _accountService.GetAllInactiveAccountsAsync(request.Page, request.PageSize);
                return Ok(ApiResponse<PaginatedResponseDto<AccountResponseDto>>.Success(result));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponse<PaginatedResponseDto<AccountResponseDto>>.Fail(400, ex.Message));
            }
        }

        [HttpGet("online")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponse<PaginatedResponseDto<AccountResponseDto>>>> GetAllOnlineAccounts([FromQuery] PaginationRequestDto request)
        {
            try
            {
                var result = await _accountService.GetAllOnlineAccountsAsync(request.Page, request.PageSize);
                return Ok(ApiResponse<PaginatedResponseDto<AccountResponseDto>>.Success(result));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponse<PaginatedResponseDto<AccountResponseDto>>.Fail(400, ex.Message));
            }
        }

        [HttpGet("offline")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponse<PaginatedResponseDto<AccountResponseDto>>>> GetAllOfflineAccounts([FromQuery] PaginationRequestDto request)
        {
            try
            {
                var result = await _accountService.GetAllOfflineAccountsAsync(request.Page, request.PageSize);
                return Ok(ApiResponse<PaginatedResponseDto<AccountResponseDto>>.Success(result));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponse<PaginatedResponseDto<AccountResponseDto>>.Fail(400, ex.Message));
            }
        }

        [HttpPut("{accountId}")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponse<AccountResponseDto>>> UpdateAccount(Guid accountId, RegisterAccountDto updateDto)
        {
            try
            {
                var result = await _accountService.UpdateAccountAsync(accountId, updateDto);
                return Ok(ApiResponse<AccountResponseDto>.Success(result));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponse<AccountResponseDto>.Fail(400, ex.Message));
            }
        }

        [HttpPost("resend-verification")]
        public async Task<ActionResult<ApiResponse<bool>>> ResendVerification(ResendVerificationDto resendDto)
        {
            try
            {
                var result = await _accountService.ResendVerificationCodeAsync(resendDto);
                return Ok(ApiResponse<bool>.Success(result));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponse<bool>.Fail(400, ex.Message));
            }
        }

        [HttpPost("verify-email")]
        public async Task<ActionResult<ApiResponse<bool>>> VerifyEmail(VerifyEmailDto verifyEmailDto)
        {
            try
            {
                var result = await _accountService.VerifyEmailAsync(verifyEmailDto);
                return Ok(ApiResponse<bool>.Success(result));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponse<bool>.Fail(400, ex.Message));
            }
        }

        [HttpPost("forgot-password")]
        public async Task<ActionResult<ApiResponse<bool>>> ForgotPassword(ForgotPasswordDto forgotPasswordDto)
        {
            try
            {
                var result = await _accountService.ForgotPasswordAsync(forgotPasswordDto);
                return Ok(ApiResponse<bool>.Success(result));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponse<bool>.Fail(400, ex.Message));
            }
        }

        [HttpPost("reset-password")]
        public async Task<ActionResult<ApiResponse<bool>>> ResetPassword(ResetPasswordDto resetPasswordDto)
        {
            try
            {
                var result = await _accountService.ResetPasswordAsync(resetPasswordDto);
                return Ok(ApiResponse<bool>.Success(result));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponse<bool>.Fail(400, ex.Message));
            }
        }
    }
} 