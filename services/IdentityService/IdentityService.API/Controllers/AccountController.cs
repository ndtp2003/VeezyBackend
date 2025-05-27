using IdentityService.Application.DTOs;
using IdentityService.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using System.Linq;
using Microsoft.AspNetCore.SignalR;
using IdentityService.API.Hubs;
using IdentityService.Application.Common;

namespace IdentityService.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AccountController : ControllerBase
    {
        private readonly IAccountService _accountService;
        private readonly IHubContext<NotificationHub> _hubContext;

        public AccountController(IAccountService accountService, IHubContext<NotificationHub> hubContext)
        {
            _accountService = accountService;
            _hubContext = hubContext;
        }

        [HttpPost("register")]
        public async Task<ActionResult<ApiResponse<AuthResponseDto>>> Register(RegisterAccountDto registerDto)
        {
            try
            {
                var result = await _accountService.RegisterAsync(registerDto);
                if (!result.Flag)
                {
                    return StatusCode(result.Code, result);
                }
                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponse<AuthResponseDto>.Fail(400, ex.Message));
            }
        }

        [HttpPost("create-admin")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponse<AuthResponseDto>>> CreateAdmin(RegisterAccountDto registerDto)
        {
            try
            {
                var result = await _accountService.CreateAdminAsync(registerDto);
                if (!result.Flag)
                {
                    return StatusCode(result.Code, result);
                }
                return Ok(result);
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
                if (!result.Flag)
                {
                    return StatusCode(result.Code, result);
                }
                return Ok(result);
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
                if (!result.Flag)
                {
                    return StatusCode(result.Code, result);
                }
                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponse<PaginatedResponseDto<AccountResponseDto>>.Fail(400, ex.Message));
            }
        }

        [HttpGet("users")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponse<PaginatedResponseDto<AccountResponseDto>>>> GetAllUsers([FromQuery] PaginationRequestDto request)
        {
            try
            {
                var result = await _accountService.GetAllUsersAsync(request.Page, request.PageSize);
                if (!result.Flag)
                {
                    return StatusCode(result.Code, result);
                }
                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponse<PaginatedResponseDto<AccountResponseDto>>.Fail(400, ex.Message));
            }
        }

        [HttpGet("event-managers")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponse<PaginatedResponseDto<AccountResponseDto>>>> GetAllEventManagers([FromQuery] PaginationRequestDto request)
        {
            try
            {
                var result = await _accountService.GetAllEventManagersAsync(request.Page, request.PageSize);
                if (!result.Flag)
                {
                    return StatusCode(result.Code, result);
                }
                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponse<PaginatedResponseDto<AccountResponseDto>>.Fail(400, ex.Message));
            }
        }

        [HttpGet("collaborators")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponse<PaginatedResponseDto<AccountResponseDto>>>> GetAllCollaborators([FromQuery] PaginationRequestDto request)
        {
            try
            {
                var result = await _accountService.GetAllCollaboratorsAsync(request.Page, request.PageSize);
                if (!result.Flag)
                {
                    return StatusCode(result.Code, result);
                }
                return Ok(result);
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
                if (!result.Flag)
                {
                    return StatusCode(result.Code, result);
                }
                return Ok(result);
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
                if (!result.Flag)
                {
                    return StatusCode(result.Code, result);
                }
                return Ok(result);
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
            catch (Exception ex)
            {
                return BadRequest(ApiResponse<AccountResponseDto>.Fail(400, ex.Message));
            }
        }

        [Authorize]
        [HttpPut("profile")]
        public async Task<ActionResult<ApiResponse<AccountResponseDto>>> UpdateProfile(UpdateAccountDto updateDto)
        {
            try
            {
                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(userId))
                {
                    return BadRequest(ApiResponse<AccountResponseDto>.Fail(400, "Invalid token: missing user id"));
                }

                if (!Guid.TryParse(userId, out Guid accountId))
                {
                    return BadRequest(ApiResponse<AccountResponseDto>.Fail(400, "Invalid token: user id is not a valid GUID"));
                }

                var result = await _accountService.UpdateAccountAsync(accountId, updateDto);
                if (!result.Flag)
                {
                    return StatusCode(result.Code, result);
                }
                await _hubContext.Clients.All.SendAsync("ReceiveNotification", $"User {result.Data.Username} updated profile.");
                return Ok(result);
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
                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(userId))
                {
                    return BadRequest(ApiResponse<bool>.Fail(400, "Invalid token: missing user id"));
                }

                if (!Guid.TryParse(userId, out Guid accountId))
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
                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(userId))
                {
                    return BadRequest(ApiResponse<bool>.Fail(400, "Invalid token: missing user id"));
                }

                if (!Guid.TryParse(userId, out Guid accountId))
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
            catch (Exception ex)
            {
                return BadRequest(ApiResponse<bool>.Fail(400, ex.Message));
            }
        }

        [HttpPost("refresh-token")]
        public async Task<ActionResult<ApiResponse<AuthResponseDto>>> RefreshToken([FromBody] RefreshTokenDto refreshTokenDto)
        {
            try
            {
                var result = await _accountService.RefreshTokenAsync(refreshTokenDto.RefreshToken);
                if (!result.Flag)
                {
                    return StatusCode(result.Code, result);
                }
                return Ok(result);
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
                if (!result.Flag)
                {
                    return StatusCode(result.Code, result);
                }
                return Ok(result);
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
                if (!result.Flag)
                {
                    return StatusCode(result.Code, result);
                }
                return Ok(result);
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
                if (!result.Flag)
                {
                    return StatusCode(result.Code, result);
                }
                return Ok(result);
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
                if (!result.Flag)
                {
                    return StatusCode(result.Code, result);
                }
                return Ok(result);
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
                if (!result.Flag)
                {
                    return StatusCode(result.Code, result);
                }
                return Ok(result);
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
                if (!result.Flag)
                {
                    return StatusCode(result.Code, result);
                }
                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponse<PaginatedResponseDto<AccountResponseDto>>.Fail(400, ex.Message));
            }
        }

        [HttpPut("{accountId}")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponse<AccountResponseDto>>> UpdateAccount(Guid accountId, UpdateAccountDto updateDto)
        {
            try
            {
                var result = await _accountService.UpdateAccountAsync(accountId, updateDto);
                if (!result.Flag)
                {
                    return StatusCode(result.Code, result);
                }
                await _hubContext.Clients.All.SendAsync("ReceiveNotification", $"Admin updated account {result.Data.Username}.");
                return Ok(result);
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
                var result = await _accountService.ResendVerificationAsync(resendDto);
                if (!result.Flag)
                {
                    return StatusCode(result.Code, result);
                }
                return Ok(result);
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
                if (!result.Flag)
                {
                    return StatusCode(result.Code, result);
                }
                return Ok(result);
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
                if (!result.Flag)
                {
                    return StatusCode(result.Code, result);
                }
                return Ok(result);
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
                if (!result.Flag)
                {
                    return StatusCode(result.Code, result);
                }
                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponse<bool>.Fail(400, ex.Message));
            }
        }

        [Authorize]
        [HttpGet("check-token")]
        public IActionResult CheckToken()
        {
            return Ok(ApiResponse<bool>.Success(200, "Token is valid", true));
        }
    }
} 