using Data.Mongo.Entities;
using IdentityService.Application.DTOs;
using IdentityService.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SharedPref.Enums;
using Microsoft.AspNetCore.Http;

namespace IdentityService.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class UserController : ControllerBase
    {
        private readonly IUserService _userService;

        public UserController(IUserService userService)
        {
            _userService = userService;
        }

        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponse<PaginatedResponseDto<User>>>> GetAllUsers([FromQuery] PaginationRequestDto request)
        {
            try
            {
                var result = await _userService.GetAllUsersAsync(request.Page, request.PageSize);
                return Ok(ApiResponse<PaginatedResponseDto<User>>.Success(result));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponse<PaginatedResponseDto<User>>.Fail(400, ex.Message));
            }
        }

        [HttpGet("event-managers")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponse<PaginatedResponseDto<User>>>> GetAllEventManagers([FromQuery] PaginationRequestDto request)
        {
            try
            {
                var result = await _userService.GetUsersByRoleAsync(Role.EventManager, request.Page, request.PageSize);
                return Ok(ApiResponse<PaginatedResponseDto<User>>.Success(result));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponse<PaginatedResponseDto<User>>.Fail(400, ex.Message));
            }
        }

        [HttpGet("collaborators")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponse<PaginatedResponseDto<User>>>> GetAllCollaborators([FromQuery] PaginationRequestDto request)
        {
            try
            {
                var result = await _userService.GetUsersByRoleAsync(Role.Collaborator, request.Page, request.PageSize);
                return Ok(ApiResponse<PaginatedResponseDto<User>>.Success(result));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponse<PaginatedResponseDto<User>>.Fail(400, ex.Message));
            }
        }

        [HttpGet("inactive")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponse<PaginatedResponseDto<User>>>> GetAllInactiveUsers([FromQuery] PaginationRequestDto request)
        {
            try
            {
                var result = await _userService.GetAllInactiveUsersAsync(request.Page, request.PageSize);
                return Ok(ApiResponse<PaginatedResponseDto<User>>.Success(result));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponse<PaginatedResponseDto<User>>.Fail(400, ex.Message));
            }
        }

        [HttpGet("{userId}")]
        public async Task<ActionResult<ApiResponse<User>>> GetUserById(Guid userId)
        {
            try
            {
                var result = await _userService.GetUserByIdAsync(userId);
                if (result == null)
                {
                    return NotFound(ApiResponse<User>.Fail(404, "User not found"));
                }
                return Ok(ApiResponse<User>.Success(result));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponse<User>.Fail(400, ex.Message));
            }
        }

        [HttpPut("{userId}")]
        public async Task<ActionResult<ApiResponse<bool>>> UpdateUser(Guid userId, User updateDto)
        {
            try
            {
                var result = await _userService.UpdateUserAsync(userId, updateDto);
                if (!result)
                {
                    return NotFound(ApiResponse<bool>.Fail(404, "User not found"));
                }
                return Ok(ApiResponse<bool>.Success(result));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponse<bool>.Fail(400, ex.Message));
            }
        }

        [HttpPut("{userId}/categories")]
        public async Task<ActionResult<ApiResponse<bool>>> UpdateUserCategories(Guid userId, List<Category> categories)
        {
            try
            {
                var result = await _userService.UpdateUserCategoriesAsync(userId, categories);
                return Ok(ApiResponse<bool>.Success(result));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponse<bool>.Fail(400, ex.Message));
            }
        }

        [HttpGet("{userId}/config")]
        public async Task<ActionResult<ApiResponse<UserConfigDto>>> GetUserConfig(Guid userId)
        {
            try
            {
                var result = await _userService.GetUserConfigAsync(userId);
                return Ok(ApiResponse<UserConfigDto>.Success(result));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponse<UserConfigDto>.Fail(400, ex.Message));
            }
        }

        [HttpPut("{userId}/config")]
        public async Task<ActionResult<ApiResponse<bool>>> UpdateUserConfig(Guid userId, UserConfigDto configDto)
        {
            try
            {
                var result = await _userService.UpdateUserConfigAsync(userId, configDto);
                return Ok(ApiResponse<bool>.Success(result));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponse<bool>.Fail(400, ex.Message));
            }
        }

        [HttpPost("{userId}/avatar")]
        public async Task<ActionResult<ApiResponse<string>>> UpdateAvatar(Guid userId, IFormFile avatarFile)
        {
            try
            {
                var result = await _userService.UpdateAvatarUrlAsync(userId, avatarFile);
                return Ok(ApiResponse<string>.Success(result));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponse<string>.Fail(400, ex.Message));
            }
        }

        [HttpGet("{userId}/avatar")]
        public async Task<ActionResult<ApiResponse<string>>> GetAvatar(Guid userId)
        {
            try
            {
                var result = await _userService.GetUserAvatarUrlAsync(userId);
                return Ok(ApiResponse<string>.Success(result));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponse<string>.Fail(400, ex.Message));
            }
        }
    }
} 