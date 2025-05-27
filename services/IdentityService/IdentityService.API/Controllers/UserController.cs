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
        public async Task<ActionResult<PaginatedResponseDto<User>>> GetAllUsers([FromQuery] PaginationRequestDto request)
        {
            try
            {
                var result = await _userService.GetAllUsersAsync(request.Page, request.PageSize);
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

        [HttpGet("event-managers")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<PaginatedResponseDto<User>>> GetAllEventManagers([FromQuery] PaginationRequestDto request)
        {
            try
            {
                var result = await _userService.GetUsersByRoleAsync(Role.EventManager, request.Page, request.PageSize);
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

        [HttpGet("collaborators")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<PaginatedResponseDto<User>>> GetAllCollaborators([FromQuery] PaginationRequestDto request)
        {
            try
            {
                var result = await _userService.GetUsersByRoleAsync(Role.Collaborator, request.Page, request.PageSize);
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
        public async Task<ActionResult<PaginatedResponseDto<User>>> GetAllInactiveUsers([FromQuery] PaginationRequestDto request)
        {
            try
            {
                var result = await _userService.GetAllInactiveUsersAsync(request.Page, request.PageSize);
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

        [HttpGet("{userId}")]
        public async Task<ActionResult<User>> GetUserById(Guid userId)
        {
            try
            {
                var result = await _userService.GetUserByIdAsync(userId);
                if (result == null)
                {
                    return NotFound(new Messenger
                    {
                        Code = 404,
                        Flag = false,
                        Status = "User not found"
                    });
                }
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

        [HttpPut("{userId}")]
        public async Task<ActionResult> UpdateUser(Guid userId, User updateDto)
        {
            try
            {
                var result = await _userService.UpdateUserAsync(userId, updateDto);
                if (!result)
                {
                    return NotFound(new Messenger
                    {
                        Code = 404,
                        Flag = false,
                        Status = "User not found"
                    });
                }
                return Ok(new Messenger
                {
                    Code = 200,
                    Flag = true,
                    Status = "User updated successfully"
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

        [HttpPut("{userId}/categories")]
        public async Task<ActionResult> UpdateUserCategories(Guid userId, List<Category> categories)
        {
            try
            {
                var result = await _userService.UpdateUserCategoriesAsync(userId, categories);
                if (!result)
                {
                    return NotFound(new Messenger
                    {
                        Code = 404,
                        Flag = false,
                        Status = "User not found"
                    });
                }
                return Ok(new Messenger
                {
                    Code = 200,
                    Flag = true,
                    Status = "User categories updated successfully"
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

        [HttpGet("{userId}/config")]
        public async Task<ActionResult<UserConfigDto>> GetUserConfig(Guid userId)
        {
            try
            {
                var result = await _userService.GetUserConfigAsync(userId);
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

        [HttpPut("{userId}/config")]
        public async Task<ActionResult> UpdateUserConfig(Guid userId, UserConfigDto configDto)
        {
            try
            {
                var result = await _userService.UpdateUserConfigAsync(userId, configDto);
                if (!result)
                {
                    return NotFound(new Messenger
                    {
                        Code = 404,
                        Flag = false,
                        Status = "User config not found"
                    });
                }
                return Ok(new Messenger
                {
                    Code = 200,
                    Flag = true,
                    Status = "User config updated successfully"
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

        [HttpPut("{userId}/avatar")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> UpdateAvatar(Guid userId, IFormFile avatarFile)
        {
            try
            {
                if (avatarFile == null || avatarFile.Length == 0)
                    return BadRequest(new Messenger { Code = 400, Status = "No file uploaded" });

                var newAvatarUrl = await _userService.UpdateAvatarUrlAsync(userId, avatarFile);
                return Ok(new Messenger { Code = 200, Status = "Avatar updated successfully", Data = new { AvatarUrl = newAvatarUrl } });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new Messenger { Code = 500, Status = ex.Message });
            }
        }

        [HttpGet("{userId}/avatar")]
        public async Task<IActionResult> GetUserAvatar(Guid userId)
        {
            try
            {
                var avatarUrl = await _userService.GetUserAvatarUrlAsync(userId);
                return Ok(new Messenger 
                { 
                    Code = 200, 
                    Status = "Success", 
                    Data = new { AvatarUrl = avatarUrl } 
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new Messenger 
                { 
                    Code = 500, 
                    Status = ex.Message 
                });
            }
        }
    }
} 