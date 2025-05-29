using IdentityService.Application.DTOs.Requests;
using IdentityService.Application.DTOs.Responses;
using IdentityService.Application.Common;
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
            var result = await _accountService.RegisterAsync(registerDto);
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        [HttpPost("create-admin")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponse<AuthResponseDto>>> CreateAdmin(RegisterAccountDto registerDto)
        {
            var result = await _accountService.CreateAdminAsync(registerDto);
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponse<PaginatedResponseDto<AccountResponseDto>>>> GetAllAccounts([FromQuery] PaginationRequestDto request)
        {
            var result = await _accountService.GetAllAccountsAsync(request.Page, request.PageSize);
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        [HttpGet("admins")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponse<PaginatedResponseDto<AccountResponseDto>>>> GetAllAdmins([FromQuery] PaginationRequestDto request)
        {
            var result = await _accountService.GetAllAdminsAsync(request.Page, request.PageSize);
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        [HttpGet("users")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponse<PaginatedResponseDto<AccountResponseDto>>>> GetAllUsers([FromQuery] PaginationRequestDto request)
        {
            var result = await _accountService.GetAllUsersAsync(request.Page, request.PageSize);
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        [HttpGet("event-managers")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponse<PaginatedResponseDto<AccountResponseDto>>>> GetAllEventManagers([FromQuery] PaginationRequestDto request)
        {
            var result = await _accountService.GetAllEventManagersAsync(request.Page, request.PageSize);
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        [HttpGet("collaborators")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponse<PaginatedResponseDto<AccountResponseDto>>>> GetAllCollaborators([FromQuery] PaginationRequestDto request)
        {
            var result = await _accountService.GetAllCollaboratorsAsync(request.Page, request.PageSize);
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        [HttpGet("{accountId}")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponse<AccountResponseDto>>> GetAccountById(Guid accountId)
        {
            var result = await _accountService.GetAccountByIdAsync(accountId);
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        [HttpPost("login")]
        public async Task<ActionResult<ApiResponse<AuthResponseDto>>> Login(LoginAccountDto loginDto)
        {
            Console.WriteLine($"[LOGIN] Endpoint hit with username: {loginDto?.Username}");
            try
            {
                var result = await _accountService.LoginAsync(loginDto);
                Console.WriteLine($"[LOGIN] Service result: Flag={result.Flag}, Code={result.Code}, Message={result.Message}");
                if (!result.Flag)
                {
                    return StatusCode(result.Code, result);
                }
                return Ok(result);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[LOGIN] Exception: {ex}");
                return StatusCode(500, new { flag = false, code = 500, data = (object)null, message = ex.Message, detail = ex.ToString() });
            }
        }

        [HttpGet("profile")]
        [Authorize]
        public async Task<ActionResult<ApiResponse<AccountResponseDto>>> GetProfile()
        {
            var subClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(subClaim))
            {
                return BadRequest(ApiResponse<AccountResponseDto>.Fail(400, "Invalid token: missing user id"));
            }

            if (!Guid.TryParse(subClaim, out Guid accountId))
            {
                return BadRequest(ApiResponse<AccountResponseDto>.Fail(400, "Invalid token: user id is not a valid GUID"));
            }

            var result = await _accountService.GetAccountByIdAsync(accountId);
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        [Authorize]
        [HttpPut("profile")]
        public async Task<ActionResult<ApiResponse<AccountResponseDto>>> UpdateProfile(UpdateProfileDto updateDto)
        {
            var subClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(subClaim))
            {
                return BadRequest(ApiResponse<AccountResponseDto>.Fail(400, "Invalid token: missing user id"));
            }

            if (!Guid.TryParse(subClaim, out Guid accountId))
            {
                return BadRequest(ApiResponse<AccountResponseDto>.Fail(400, "Invalid token: user id is not a valid GUID"));
            }

            var result = await _accountService.UpdateAccountAsync(accountId, updateDto);
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        [Authorize]
        [HttpPost("change-password")]
        public async Task<ActionResult<ApiResponse<bool>>> ChangePassword(ChangePasswordDto changePasswordDto)
        {
            var subClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(subClaim))
            {
                return BadRequest(ApiResponse<bool>.Fail(400, "Invalid token: missing user id"));
            }

            if (!Guid.TryParse(subClaim, out Guid accountId))
            {
                return BadRequest(ApiResponse<bool>.Fail(400, "Invalid token: user id is not a valid GUID"));
            }

            var result = await _accountService.ChangePasswordAsync(accountId, changePasswordDto);
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        [Authorize]
        [HttpPost("logout")]
        public async Task<ActionResult<ApiResponse<bool>>> Logout()
        {
            var subClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(subClaim))
            {
                return BadRequest(ApiResponse<bool>.Fail(400, "Invalid token: missing user id"));
            }

            if (!Guid.TryParse(subClaim, out Guid accountId))
            {
                return BadRequest(ApiResponse<bool>.Fail(400, "Invalid token: user id is not a valid GUID"));
            }

            var result = await _accountService.LogoutAsync(accountId);
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        [HttpPost("refresh-token")]
        public async Task<ActionResult<ApiResponse<AuthResponseDto>>> RefreshToken([FromBody] RefreshTokenDto refreshTokenDto)
        {
            var result = await _accountService.RefreshTokenAsync(refreshTokenDto.RefreshToken);
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        [Authorize(Roles = "Admin")]
        [HttpPost("{accountId}/deactivate")]
        public async Task<ActionResult<ApiResponse<bool>>> DeactivateAccount(Guid accountId)
        {
            var result = await _accountService.DeactivateAccountAsync(accountId);
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        [Authorize(Roles = "Admin")]
        [HttpPost("{accountId}/activate")]
        public async Task<ActionResult<ApiResponse<bool>>> ActivateAccount(Guid accountId)
        {
            var result = await _accountService.ActivateAccountAsync(accountId);
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        [HttpGet("blocked")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponse<PaginatedResponseDto<AccountResponseDto>>>> GetAllBlockedUsers([FromQuery] PaginationRequestDto request)
        {
            var result = await _accountService.GetAllBlockedUsersAsync(request.Page, request.PageSize);
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        [HttpGet("inactive")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponse<PaginatedResponseDto<AccountResponseDto>>>> GetAllInactiveAccounts([FromQuery] PaginationRequestDto request)
        {
            var result = await _accountService.GetAllInactiveAccountsAsync(request.Page, request.PageSize);
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        [HttpGet("online")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponse<PaginatedResponseDto<AccountResponseDto>>>> GetAllOnlineAccounts([FromQuery] PaginationRequestDto request)
        {
            var result = await _accountService.GetAllOnlineAccountsAsync(request.Page, request.PageSize);
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        [HttpGet("offline")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponse<PaginatedResponseDto<AccountResponseDto>>>> GetAllOfflineAccounts([FromQuery] PaginationRequestDto request)
        {
            var result = await _accountService.GetAllOfflineAccountsAsync(request.Page, request.PageSize);
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        [HttpPut("{accountId}")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponse<AccountResponseDto>>> UpdateAccount(Guid accountId, UpdateProfileDto updateDto)
        {
            var result = await _accountService.UpdateAccountAsync(accountId, updateDto);
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        [HttpPost("resend-verification")]
        public async Task<ActionResult<ApiResponse<bool>>> ResendVerification(ResendVerificationDto resendDto)
        {
            var result = await _accountService.ResendVerificationCodeAsync(resendDto);
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        [HttpPost("verify-email")]
        public async Task<ActionResult<ApiResponse<bool>>> VerifyEmail(VerifyEmailDto verifyEmailDto)
        {
            var result = await _accountService.VerifyEmailAsync(verifyEmailDto);
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        [HttpPost("forgot-password")]
        public async Task<ActionResult<ApiResponse<bool>>> ForgotPassword(ForgotPasswordDto forgotPasswordDto)
        {
            var result = await _accountService.ForgotPasswordAsync(forgotPasswordDto);
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        [HttpPost("reset-password")]
        public async Task<ActionResult<ApiResponse<bool>>> ResetPassword(ResetPasswordDto resetPasswordDto)
        {
            var result = await _accountService.ResetPasswordAsync(resetPasswordDto);
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }
    }
} 