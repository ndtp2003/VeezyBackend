using IdentityService.Application.DTOs;
using IdentityService.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using System.Linq;
using Microsoft.AspNetCore.SignalR;
using IdentityService.API.Hubs;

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
        public async Task<ActionResult<Messenger>> Register(RegisterAccountDto registerDto)
        {
            try
            {
                var result = await _accountService.RegisterAsync(registerDto);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest(new Messenger
                {
                    Code = 400,
                    Flag = false,
                    Status = ex.Message,
                });
            }
        }

        [HttpPost("create-admin")]
        //[Authorize(Roles = "Admin")]
        public async Task<ActionResult<AuthResponseDto>> CreateAdmin(RegisterAccountDto registerDto)
        {
            try
            {
                var result = await _accountService.CreateAdminAsync(registerDto);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<PaginatedResponseDto<AccountResponseDto>>> GetAllAccounts([FromQuery] PaginationRequestDto request)
        {
            try
            {
                var result = await _accountService.GetAllAccountsAsync(request.Page, request.PageSize);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest(new Messenger
                {
                    Code = 400,
                    Flag = false,
                    Status = ex.Message
                });
            }
        }

        [HttpGet("admins")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<PaginatedResponseDto<AccountResponseDto>>> GetAllAdmins([FromQuery] PaginationRequestDto request)
        {
            try
            {
                var result = await _accountService.GetAllAdminsAsync(request.Page, request.PageSize);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest(new Messenger
                {
                    Code = 400,
                    Flag = false,
                    Status = ex.Message
                });
            }
        }

        [HttpGet("{accountId}")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<AccountResponseDto>> GetAccountById(Guid accountId)
        {
            try
            {
                var result = await _accountService.GetAccountByIdAsync(accountId);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpPost("login")]
        public async Task<ActionResult<AuthResponseDto>> Login(LoginAccountDto loginDto)
        {
            try
            {
                var result = await _accountService.LoginAsync(loginDto);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpGet("profile")]
        [Authorize]
        public async Task<IActionResult> GetProfile()
        {
            try
            {
                var subClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(subClaim))
                {
                    return BadRequest(new Messenger
                    {
                        Code = 400,
                        Flag = false,
                        Status = "Invalid token: missing sub claim"
                    });
                }

                if (!Guid.TryParse(subClaim, out Guid accountId))
                {
                    return BadRequest(new Messenger
                    {
                        Code = 400,
                        Flag = false,
                        Status = "Invalid token: sub claim is not a valid GUID"
                    });
                }

                var account = await _accountService.GetAccountByIdAsync(accountId);
                return Ok(new Messenger
                {
                    Code = 200,
                    Flag = true,
                    Status = "Get profile successfully",
                    Data = account
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new Messenger
                {
                    Code = 400,
                    Flag = false,
                    Status = ex.Message
                });
            }
        }

        [Authorize]
        [HttpPut("profile")]
        public async Task<ActionResult<AccountResponseDto>> UpdateProfile([FromBody] UpdateAccountDto updateDto)
        {
            if (updateDto == null)
            {
                return BadRequest(new { message = "Input is null" });
            }
            if (!ModelState.IsValid)
            {
                var errors = ModelState
                    .Where(x => x.Value.Errors.Count > 0)
                    .Select(x => new
                    {
                        Field = x.Key,
                        Errors = x.Value.Errors.Select(e => e.ErrorMessage).ToArray()
                    });
                return BadRequest(new
                {
                    message = "Invalid input",
                    details = errors
                });
            }
            try
            {
                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(userId))
                {
                    return BadRequest(new Messenger
                    {
                        Code = 400,
                        Flag = false,
                        Status = "Invalid token: missing sub claim"
                    });
                }

                if (!Guid.TryParse(userId, out Guid accountId))
                {
                    return BadRequest(new Messenger
                    {
                        Code = 400,
                        Flag = false,
                        Status = "Invalid token: sub claim is not a valid GUID"
                    });
                }

                var result = await _accountService.UpdateAccountAsync(accountId, updateDto);
                await _hubContext.Clients.All.SendAsync("ReceiveNotification", $"User {result.Username} updated profile.");
                return Ok(new { message = "User information updated successfully", data = result });
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [Authorize]
        [HttpPost("change-password")]
        public async Task<ActionResult> ChangePassword(ChangePasswordDto changePasswordDto)
        {
            try
            {
                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(userId))
                {
                    return BadRequest(new Messenger
                    {
                        Code = 400,
                        Flag = false,
                        Status = "Invalid token: missing sub claim"
                    });
                }

                if (!Guid.TryParse(userId, out Guid accountId))
                {
                    return BadRequest(new Messenger
                    {
                        Code = 400,
                        Flag = false,
                        Status = "Invalid token: sub claim is not a valid GUID"
                    });
                }

                var result = await _accountService.ChangePasswordAsync(accountId, changePasswordDto);
                return Ok(new { message = "Password changed successfully" });
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [Authorize]
        [HttpPost("logout")]
        public async Task<ActionResult> Logout()
        {
            try
            {
                var subClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(subClaim))
                {
                    return BadRequest(new Messenger
                    {
                        Code = 400,
                        Flag = false,
                        Status = "Invalid token: missing sub claim"
                    });
                }

                if (!Guid.TryParse(subClaim, out Guid accountId))
                {
                    return BadRequest(new Messenger
                    {
                        Code = 400,
                        Flag = false,
                        Status = "Invalid token: sub claim is not a valid GUID"
                    });
                }

                var result = await _accountService.LogoutAsync(accountId);
                return Ok(new Messenger
                {
                    Code = 200,
                    Flag = true,
                    Status = "Logged out successfully"
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new Messenger
                {
                    Code = 400,
                    Flag = false,
                    Status = ex.Message
                });
            }
        }

        [HttpPost("refresh-token")]
        public async Task<ActionResult<AuthResponseDto>> RefreshToken([FromBody] string refreshToken)
        {
            try
            {
                var result = await _accountService.RefreshTokenAsync(refreshToken);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [Authorize(Roles = "Admin")]
        [HttpPost("{accountId}/deactivate")]
        public async Task<ActionResult> DeactivateAccount(Guid accountId)
        {
            try
            {
                var result = await _accountService.DeactivateAccountAsync(accountId);
                return Ok(new { message = "Account deactivated successfully" });
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [Authorize(Roles = "Admin")]
        [HttpPost("{accountId}/activate")]
        public async Task<ActionResult> ActivateAccount(Guid accountId)
        {
            try
            {
                var result = await _accountService.ActivateAccountAsync(accountId);
                return Ok(new { message = "Account activated successfully" });
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpGet("blocked")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<PaginatedResponseDto<AccountResponseDto>>> GetAllBlockedUsers([FromQuery] PaginationRequestDto request)
        {
            try
            {
                var result = await _accountService.GetAllBlockedUsersAsync(request.Page, request.PageSize);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest(new Messenger
                {
                    Code = 400,
                    Flag = false,
                    Status = ex.Message
                });
            }
        }

        [HttpGet("inactive")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<PaginatedResponseDto<AccountResponseDto>>> GetAllInactiveAccounts([FromQuery] PaginationRequestDto request)
        {
            try
            {
                var result = await _accountService.GetAllInactiveAccountsAsync(request.Page, request.PageSize);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest(new Messenger
                {
                    Code = 400,
                    Flag = false,
                    Status = ex.Message
                });
            }
        }

        [HttpGet("online")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<PaginatedResponseDto<AccountResponseDto>>> GetAllOnlineAccounts([FromQuery] PaginationRequestDto request)
        {
            try
            {
                var result = await _accountService.GetAllOnlineAccountsAsync(request.Page, request.PageSize);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest(new Messenger
                {
                    Code = 400,
                    Flag = false,
                    Status = ex.Message
                });
            }
        }

        [HttpGet("offline")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<PaginatedResponseDto<AccountResponseDto>>> GetAllOfflineAccounts([FromQuery] PaginationRequestDto request)
        {
            try
            {
                var result = await _accountService.GetAllOfflineAccountsAsync(request.Page, request.PageSize);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest(new Messenger
                {
                    Code = 400,
                    Flag = false,
                    Status = ex.Message
                });
            }
        }

        [HttpPut("{accountId}")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<AccountResponseDto>> UpdateAccount(Guid accountId, [FromBody] UpdateAccountDto updateDto)
        {
            try
            {
                var result = await _accountService.UpdateAccountAsync(accountId, updateDto);
                await _hubContext.Clients.All.SendAsync("ReceiveNotification", $"User {result.Username} updated profile.");
                return Ok(new { message = "User information updated successfully", data = result });
            }
            catch (Exception ex)
            {
                return BadRequest(new Messenger
                {
                    Code = 400,
                    Flag = false,
                    Status = ex.Message
                });
            }
        }

        [HttpPost("resend-verification")]
        public async Task<ActionResult<Messenger>> ResendVerification(ResendVerificationDto resendDto)
        {
            try
            {
                var result = await _accountService.ResendVerificationCodeAsync(resendDto);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest(new Messenger
                {
                    Code = 400,
                    Flag = false,
                    Status = ex.Message
                });
            }
        }

        [HttpPost("verify-email")]
        public async Task<ActionResult<Messenger>> VerifyEmail(VerifyEmailDto verifyEmailDto)
        {
            try
            {
                var result = await _accountService.VerifyEmailAsync(verifyEmailDto);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest(new Messenger
                {
                    Code = 400,
                    Flag = false,
                    Status = ex.Message
                });
            }
        }

        [HttpPost("forgot-password")]
        public async Task<ActionResult<Messenger>> ForgotPassword(ForgotPasswordDto forgotPasswordDto)
        {
            try
            {
                var result = await _accountService.ForgotPasswordAsync(forgotPasswordDto);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest(new Messenger
                {
                    Code = 400,
                    Flag = false,
                    Status = ex.Message
                });
            }
        }

        [HttpPost("reset-password")]
        public async Task<ActionResult<Messenger>> ResetPassword(ResetPasswordDto resetPasswordDto)
        {
            try
            {
                var result = await _accountService.ResetPasswordAsync(resetPasswordDto);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest(new Messenger
                {
                    Code = 400,
                    Flag = false,
                    Status = ex.Message
                });
            }
        }

        [Authorize]
        [HttpGet("check-token")]
        public IActionResult CheckToken()
        {
            var claims = User.Claims.Select(c => new { c.Type, c.Value }).ToList();
            return Ok(new { message = "Token is valid", claims });
        }
    }
} 