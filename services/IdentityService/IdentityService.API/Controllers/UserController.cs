using Data.Mongo.Entities;
using IdentityService.Application.DTOs.Requests;
using IdentityService.Application.DTOs.Responses;
using IdentityService.Application.Common;
using IdentityService.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SharedPref.Enums;
using Microsoft.AspNetCore.Http;
using System.Security.Claims;
using Microsoft.AspNetCore.SignalR;
using SharedPref.Hubs;
using System.Web;

namespace IdentityService.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    //[Authorize]
    public class UserController : ControllerBase
    {
        private readonly IUserService _userService;
        private readonly IHubContext<NotificationHub> _hubContext;

        public UserController(IUserService userService, IHubContext<NotificationHub> hubContext)
        {
            _userService = userService;
            _hubContext = hubContext;
        }

        //[HttpGet]
        //[Authorize(Roles = "Admin")]
        //public async Task<ActionResult<ApiResponse<PaginatedResponseDto<User>>>> GetAllUsers([FromQuery] PaginationRequestDto request)
        //{
        //    var result = await _userService.GetAllUsersAsync(request.Page, request.PageSize);
        //    if (result.Flag)
        //        await _hubContext.Clients.All.SendAsync("UserListFetched", result.Data);
        //    if (!result.Flag)
        //    {
        //        return StatusCode(result.Code, result);
        //    }
        //    return Ok(result);
        //}

        //[HttpGet("admins")]
        //[Authorize(Roles = "Admin")]
        //public async Task<ActionResult<ApiResponse<PaginatedResponseDto<User>>>> GetAllAdmins([FromQuery] PaginationRequestDto request)
        //{
        //    var result = await _userService.GetAllAdminUsersAsync(request.Page, request.PageSize);
        //    if (result.Flag)
        //        await _hubContext.Clients.All.SendAsync("AdminListFetched", result.Data);
        //    if (!result.Flag)
        //    {
        //        return StatusCode(result.Code, result);
        //    }
        //    return Ok(result);
        //}

        //[HttpGet("customers")]
        //[Authorize(Roles = "Admin")]
        //public async Task<ActionResult<ApiResponse<PaginatedResponseDto<User>>>> GetAllCustomers([FromQuery] PaginationRequestDto request)
        //{
        //    var result = await _userService.GetAllCustomerUsersAsync(request.Page, request.PageSize);
        //    if (result.Flag)
        //        await _hubContext.Clients.All.SendAsync("CustomerListFetched", result.Data);
        //    if (!result.Flag)
        //    {
        //        return StatusCode(result.Code, result);
        //    }
        //    return Ok(result);
        //}

        //[HttpGet("event-managers")]
        //[Authorize(Roles = "Admin")]
        //public async Task<ActionResult<ApiResponse<PaginatedResponseDto<User>>>> GetAllEventManagers([FromQuery] PaginationRequestDto request)
        //{
        //    var result = await _userService.GetUsersByRoleAsync(Role.EventManager, request.Page, request.PageSize);
        //    if (result.Flag)
        //        await _hubContext.Clients.All.SendAsync("EventManagerListFetched", result.Data);
        //    if (!result.Flag)
        //    {
        //        return StatusCode(result.Code, result);
        //    }
        //    return Ok(result);
        //}

        //[HttpGet("collaborators")]
        //[Authorize(Roles = "Admin")]
        //public async Task<ActionResult<ApiResponse<PaginatedResponseDto<User>>>> GetAllCollaborators([FromQuery] PaginationRequestDto request)
        //{
        //    var result = await _userService.GetUsersByRoleAsync(Role.Collaborator, request.Page, request.PageSize);
        //    if (result.Flag)
        //        await _hubContext.Clients.All.SendAsync("CollaboratorListFetched", result.Data);
        //    if (!result.Flag)
        //    {
        //        return StatusCode(result.Code, result);
        //    }
        //    return Ok(result);
        //}

        //[HttpGet("inactive")]
        //[Authorize(Roles = "Admin")]
        //public async Task<ActionResult<ApiResponse<PaginatedResponseDto<User>>>> GetAllInactiveUsers([FromQuery] PaginationRequestDto request)
        //{
        //    var result = await _userService.GetAllInactiveUsersAsync(request.Page, request.PageSize);
        //    if (result.Flag)
        //        await _hubContext.Clients.All.SendAsync("InactiveUserListFetched", result.Data);
        //    if (!result.Flag)
        //    {
        //        return StatusCode(result.Code, result);
        //    }
        //    return Ok(result);
        //}

        // New comprehensive search endpoints with UserAccountFilterDto
        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponse<PaginatedResponseDto<UserAccountResponseDto>>>> GetAllUsers(
            [FromQuery] string? searchTerm = null,
            [FromQuery] string? role = null,
            [FromQuery] bool? isActive = null,
            [FromQuery] bool? isOnline = null,
            [FromQuery] bool? isEmailVerified = null,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 10,
            [FromQuery] string? sortBy = null,
            [FromQuery] bool sortDescending = true)
        {
            // URL decode search term
            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                searchTerm = HttpUtility.UrlDecode(searchTerm);
            }

            var filter = new UserAccountFilterDto
            {
                SearchTerm = searchTerm,
                Role = role,
                IsActive = isActive,
                IsOnline = isOnline,
                IsEmailVerified = isEmailVerified,
                Page = page,
                PageSize = pageSize,
                SortBy = sortBy,
                SortDescending = sortDescending
            };

            var result = await _userService.GetUsersWithAccountFilterAsync(filter);
            if (result.Flag)
                await _hubContext.Clients.All.SendAsync("UserListFetched", result.Data);
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        [HttpGet("admins")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponse<PaginatedResponseDto<UserAccountResponseDto>>>> GetAllAdmins(
            [FromQuery] string? searchTerm = null,
            [FromQuery] bool? isActive = null,
            [FromQuery] bool? isOnline = null,
            [FromQuery] bool? isEmailVerified = null,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 10,
            [FromQuery] string? sortBy = null,
            [FromQuery] bool sortDescending = true)
        {
            // URL decode search term
            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                searchTerm = HttpUtility.UrlDecode(searchTerm);
            }

            var filter = new UserAccountFilterDto
            {
                SearchTerm = searchTerm,
                Role = "Admin", // Fixed role for admin search
                IsActive = isActive,
                IsOnline = isOnline,
                IsEmailVerified = isEmailVerified,
                Page = page,
                PageSize = pageSize,
                SortBy = sortBy,
                SortDescending = sortDescending
            };

            var result = await _userService.GetAllAdminsWithFilterAsync(filter);
            if (result.Flag)
                await _hubContext.Clients.All.SendAsync("AdminListFetched", result.Data);
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        [HttpGet("customers")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponse<PaginatedResponseDto<UserAccountResponseDto>>>> GetAllCustomers(
            [FromQuery] string? searchTerm = null,
            [FromQuery] bool? isActive = null,
            [FromQuery] bool? isOnline = null,
            [FromQuery] bool? isEmailVerified = null,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 10,
            [FromQuery] string? sortBy = null,
            [FromQuery] bool sortDescending = true)
        {
            // URL decode search term
            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                searchTerm = HttpUtility.UrlDecode(searchTerm);
            }

            var filter = new UserAccountFilterDto
            {
                SearchTerm = searchTerm,
                Role = "Customer", // Fixed role for customer search
                IsActive = isActive,
                IsOnline = isOnline,
                IsEmailVerified = isEmailVerified,
                Page = page,
                PageSize = pageSize,
                SortBy = sortBy,
                SortDescending = sortDescending
            };

            var result = await _userService.GetAllCustomersWithFilterAsync(filter);
            if (result.Flag)
                await _hubContext.Clients.All.SendAsync("CustomerListFetched", result.Data);
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        [HttpGet("collaborators")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponse<PaginatedResponseDto<UserAccountResponseDto>>>> GetAllCollaborators(
            [FromQuery] string? searchTerm = null,
            [FromQuery] bool? isActive = null,
            [FromQuery] bool? isOnline = null,
            [FromQuery] bool? isEmailVerified = null,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 10,
            [FromQuery] string? sortBy = null,
            [FromQuery] bool sortDescending = true)
        {
            // URL decode search term
            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                searchTerm = HttpUtility.UrlDecode(searchTerm);
            }

            var filter = new UserAccountFilterDto
            {
                SearchTerm = searchTerm,
                Role = "Collaborator", // Fixed role for collaborator search
                IsActive = isActive,
                IsOnline = isOnline,
                IsEmailVerified = isEmailVerified,
                Page = page,
                PageSize = pageSize,
                SortBy = sortBy,
                SortDescending = sortDescending
            };

            var result = await _userService.GetAllCollaboratorsWithFilterAsync(filter);
            if (result.Flag)
                await _hubContext.Clients.All.SendAsync("CollaboratorListFetched", result.Data);
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        [HttpGet("event-managers")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponse<PaginatedResponseDto<UserAccountResponseDto>>>> GetAllEventManagers(
            [FromQuery] string? searchTerm = null,
            [FromQuery] bool? isActive = null,
            [FromQuery] bool? isOnline = null,
            [FromQuery] bool? isEmailVerified = null,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 10,
            [FromQuery] string? sortBy = null,
            [FromQuery] bool sortDescending = true)
        {
            // URL decode search term
            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                searchTerm = HttpUtility.UrlDecode(searchTerm);
            }

            var filter = new UserAccountFilterDto
            {
                SearchTerm = searchTerm,
                Role = "EventManager", // Fixed role for collaborator search
                IsActive = isActive,
                IsOnline = isOnline,
                IsEmailVerified = isEmailVerified,
                Page = page,
                PageSize = pageSize,
                SortBy = sortBy,
                SortDescending = sortDescending
            };

            var result = await _userService.GetAllEventManagersWithFilterAsync(filter);
            if (result.Flag)
                await _hubContext.Clients.All.SendAsync("EventManagerListFetched", result.Data);
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        [HttpGet("inactive")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponse<PaginatedResponseDto<UserAccountResponseDto>>>> GetAllInactiveUsers(
            [FromQuery] string? searchTerm = null,
            [FromQuery] string? role = null,
            [FromQuery] bool? isOnline = null,
            [FromQuery] bool? isEmailVerified = null,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 10,
            [FromQuery] string? sortBy = null,
            [FromQuery] bool sortDescending = true)
        {
            // URL decode search term
            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                searchTerm = HttpUtility.UrlDecode(searchTerm);
            }

            var filter = new UserAccountFilterDto
            {
                SearchTerm = searchTerm,
                Role = role,
                IsActive = false, // Fixed to inactive for inactive user search
                IsOnline = isOnline,
                IsEmailVerified = isEmailVerified,
                Page = page,
                PageSize = pageSize,
                SortBy = sortBy,
                SortDescending = sortDescending
            };

            var result = await _userService.GetAllInactiveUsersWithFilterAsync(filter);
            if (result.Flag)
                await _hubContext.Clients.All.SendAsync("InactiveUserListFetched", result.Data);
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        [HttpGet("{userId}")]
        public async Task<ActionResult<ApiResponse<User>>> GetUserById(Guid userId)
        {
            var result = await _userService.GetUserByIdAsync(userId);
            if (result.Flag)
                await _hubContext.Clients.User(userId.ToString()).SendAsync("UserFetched", result.Data);
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        [HttpPut("{userId}")]
        public async Task<ActionResult<ApiResponse<bool>>> UpdateUser(Guid userId, [FromBody] UpdateUserDto updateDto)
        {
            // Check model state first
            if (!ModelState.IsValid)
            {
                var response = ApiResponseHelper.CreateErrorResponse<bool>(ModelState);
                return BadRequest(response);
            }

            // Get current user ID from token

            var accountIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(accountIdClaim))
            {
                return BadRequest(ApiResponse<bool>.Fail(400, "Invalid token: missing account id"));
            }
            // Map accountId to userId
            var userResult = await _userService.GetUserByAccountIdAsync(accountIdClaim);
            if (!userResult.Flag || userResult.Data == null)
            {
                return BadRequest(ApiResponse<bool>.Fail(400, "User not found for account id"));
            }
            var currentUserId = userResult.Data.UserId.ToString();
            // Check if user is trying to update their own profile or is an admin
            var isAdmin = User.IsInRole("Admin");
            if (currentUserId != userId.ToString() && !isAdmin)
            {
                return Forbid();
            }

            var result = await _userService.UpdateUserAsync(userId, updateDto);
            if (result.Flag)
                await _hubContext.Clients.All.SendAsync("UserUpdated", updateDto);
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        [HttpGet("{userId}/config")]
        public async Task<ActionResult<ApiResponse<UserConfigDto>>> GetUserConfig(Guid userId)
        {
            var result = await _userService.GetUserConfigAsync(userId);
            if (result.Flag)
                await _hubContext.Clients.User(userId.ToString()).SendAsync("UserConfigFetched", result.Data);
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        [HttpPut("{userId}/config")]
        public async Task<ActionResult<ApiResponse<bool>>> UpdateUserConfig(Guid userId, UserConfigDto configDto)
        {
            // Check model state first
            if (!ModelState.IsValid)
            {
                var response = ApiResponseHelper.CreateErrorResponse<bool>(ModelState);
                return BadRequest(response);
            }

            var result = await _userService.UpdateUserConfigAsync(userId, configDto);
            if (result.Flag)
                await _hubContext.Clients.User(userId.ToString()).SendAsync("UserConfigUpdated", configDto);
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        [HttpPost("{userId}/avatar")]
        public async Task<ActionResult<ApiResponse<string>>> UpdateAvatar(Guid userId, IFormFile avatarFile)
        {
            var result = await _userService.UpdateAvatarUrlAsync(userId, avatarFile);
            if (result.Flag)
                await _hubContext.Clients.All.SendAsync("UserAvatarUpdated", result.Data);
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        [HttpGet("{userId}/avatar")]
        public async Task<ActionResult<ApiResponse<string>>> GetAvatar(Guid userId)
        {
            var result = await _userService.GetUserAvatarUrlAsync(userId);
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }
    }
} 