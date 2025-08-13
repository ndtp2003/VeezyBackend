using EventService.Application.DTOs.Requests;
using EventService.Application.DTOs.Responses;
using EventService.Application.Common;
using EventService.Application.Interfaces;
using EventService.Domain.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Data.Mongo.Entities;
using Microsoft.AspNetCore.SignalR;
using System.Text.Json;
using SharedPref.Hubs;
using Microsoft.Extensions.Logging;
using SharedPref.Enums;
using QRCoder.Extensions;
using System.Web;

namespace EventService.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class EventController : ControllerBase
    {
        private readonly IEventService _eventService;
        private readonly IStorageService _storageService;

        public EventController(IEventService eventService, IStorageService storageService)
        {
            _eventService = eventService;
            _storageService = storageService;
        }

        [HttpPost]
        [Authorize(Roles = "Admin,EventManager")]
        public async Task<ActionResult<ApiResponse<EventResponseDto>>> CreateEvent(
            CreateEventDto createEventDto,
            [FromServices] IHubContext<SharedPref.Hubs.NotificationHub> hubContext)
        {
            var accountId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(accountId))
            {
                return BadRequest(ApiResponse<EventResponseDto>.Fail(400, "Invalid token: missing user id"));
            }
            var user = await _eventService.GetUserByAccountId(accountId);
            if (user == null)
            {
                return BadRequest(ApiResponse<EventResponseDto>.Fail(400, "User not found"));
            }
            var userId = user.UserId.ToString();
            var result = await _eventService.CreateEventAsync(createEventDto, userId);
            if (result.Flag)
            {
                await hubContext.Clients.All.SendAsync("OnEventCreated", result.Data);
                // Admin notification is already handled in EventService, no need to duplicate here
            }
            return Ok(result);
        }

        [HttpGet("{eventId}")]
        public async Task<ActionResult<ApiResponse<EventResponseDto>>> GetEvent(Guid eventId)
        {
            var result = await _eventService.GetEventByIdAsync(eventId);
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        [HttpGet("creator")]
        [Authorize(Roles = "Admin,EventManager")]
        public async Task<ActionResult<ApiResponse<PaginatedResponseDto<EventResponseDto>>>> GetEventsByCreator([FromQuery] PaginationRequestDto pagination)
        {
            var accountId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(accountId))
            {
                return BadRequest(ApiResponse<PaginatedResponseDto<EventResponseDto>>.Fail(400, "Invalid token: missing user id"));
            }

            // Convert accountId to userId similar to CreateEvent endpoint
            var user = await _eventService.GetUserByAccountId(accountId);
            if (user == null)
            {
                return BadRequest(ApiResponse<PaginatedResponseDto<EventResponseDto>>.Fail(400, "User not found"));
            }

            var userId = user.UserId.ToString();
            var result = await _eventService.GetEventsByCreatorAsync(userId, pagination);
            return Ok(result);
        }
        [HttpGet("creatorApproved")]
        [Authorize(Roles = "Admin,EventManager")]
        public async Task<ActionResult<ApiResponse<PaginatedResponseDto<EventResponseDto>>>> GetEventsByCreatorApprove([FromQuery] PaginationRequestDto pagination)
        {
            var accountId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(accountId))
            {
                return BadRequest(ApiResponse<PaginatedResponseDto<EventResponseDto>>.Fail(400, "Invalid token: missing user id"));
            }

            var user = await _eventService.GetUserByAccountId(accountId);
            if (user == null)
            {
                return BadRequest(ApiResponse<PaginatedResponseDto<EventResponseDto>>.Fail(400, "User not found"));
            }

            var userId = user.UserId.ToString();
            var result = await _eventService.GetEventsByCreatorApprovedAsync(userId, pagination);
            return Ok(result);
        }

        [HttpGet("managed")]
        [Authorize(Roles = "Admin,EventManager")]
        public async Task<ActionResult<ApiResponse<PaginatedResponseDto<EventResponseDto>>>> GetManagedEvents([FromQuery] PaginationRequestDto pagination)
        {
            var accountId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(accountId))
            {
                return BadRequest(ApiResponse<PaginatedResponseDto<EventResponseDto>>.Fail(400, "Invalid token: missing user id"));
            }

            // Convert accountId to userId similar to CreateEvent endpoint
            var user = await _eventService.GetUserByAccountId(accountId);
            if (user == null)
            {
                return BadRequest(ApiResponse<PaginatedResponseDto<EventResponseDto>>.Fail(400, "User not found"));
            }

            var userId = user.UserId.ToString();
            var result = await _eventService.GetManagedEventsAsync(userId, pagination);
            return Ok(result);
        }

        [HttpGet("pending")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponse<PaginatedResponseDto<EventResponseDto>>>> GetPendingEvents(
            [FromQuery] PaginationRequestDto pagination,
            [FromQuery] string? searchTerm = null,
            [FromQuery] string? createdByFullName = null,
            [FromQuery] List<string>? categoryIds = null,
            [FromQuery] string? location = null,
            [FromQuery] DateTime? startFrom = null,
            [FromQuery] DateTime? startTo = null,
            [FromQuery] DateTime? endFrom = null,
            [FromQuery] DateTime? endTo = null,
            [FromQuery] string? createdBy = null,
            [FromQuery] string? sortBy = "CreatedAt",
            [FromQuery] bool sortDescending = true)
        {
            // URL decode parameters
            if (!string.IsNullOrEmpty(searchTerm))
            {
                searchTerm = HttpUtility.UrlDecode(searchTerm);
            }
            
            if (!string.IsNullOrEmpty(createdByFullName))
            {
                createdByFullName = HttpUtility.UrlDecode(createdByFullName);
            }

            var filter = new EventStatusFilterDto
            {
                SearchTerm = searchTerm,
                CreatedByFullName = createdByFullName,
                CategoryIds = categoryIds,
                Location = location,
                StartFrom = startFrom,
                StartTo = startTo,
                EndFrom = endFrom,
                EndTo = endTo,
                CreatedBy = createdBy,
                SortBy = sortBy,
                SortDescending = sortDescending
            };

            var result = await _eventService.GetPendingEventsAsync(pagination, filter);
            return Ok(result);
        }

        [HttpPost("{eventId}/approve")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponse<EventResponseDto>>> ApproveEvent(
            Guid eventId,
            ApproveEventDto approveEventDto,
            [FromServices] IHubContext<SharedPref.Hubs.NotificationHub> hubContext)
        {
            var adminId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(adminId))
            {
                return BadRequest(ApiResponse<EventResponseDto>.Fail(400, "Invalid token: missing admin id"));
            }
            var user = await _eventService.GetUserByAccountId(adminId);
            if (user == null)
            {
                return BadRequest(ApiResponse<EventResponseDto>.Fail(400, "User not found"));
            }
            var result = await _eventService.ApproveEventAsync(eventId, approveEventDto, user.UserId.ToString());
            if (result.Flag)
            {
                await hubContext.Clients.All.SendAsync("OnEventApproved", result.Data);
            }
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        [HttpPost("{eventId}/cancel")]
        [Authorize(Roles = "Admin,EventManager")]
        public async Task<ActionResult<ApiResponse<bool>>> CancelEvent(
            Guid eventId,
            [FromServices] IHubContext<NotificationHub> hubContext)
        {
            var accountId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(accountId))
            {
                return BadRequest(ApiResponse<bool>.Fail(400, "Invalid token: missing user id"));
            }
            var user = await _eventService.GetUserByAccountId(accountId);
            if (user == null)
            {
                return BadRequest(ApiResponse<bool>.Fail(400, "User not found"));
            }
            var userId = user.UserId.ToString();
            var result = await _eventService.CancelEventAsync(eventId, userId);
            if (result.Flag)
            {
                await hubContext.Clients.All.SendAsync("OnEventCancelled", new { EventId = eventId });
            }
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        [HttpGet("approved")]
        public async Task<ActionResult<ApiResponse<PaginatedResponseDto<EventResponseDto>>>> GetApprovedEvents(
            [FromQuery] PaginationRequestDto pagination,
            [FromQuery] string? searchTerm = null,
            [FromQuery] string? createdByFullName = null,
            [FromQuery] List<string>? categoryIds = null,
            [FromQuery] string? location = null,
            [FromQuery] DateTime? startFrom = null,
            [FromQuery] DateTime? startTo = null,
            [FromQuery] DateTime? endFrom = null,
            [FromQuery] DateTime? endTo = null,
            [FromQuery] string? createdBy = null,
            [FromQuery] string? sortBy = "CreatedAt",
            [FromQuery] bool sortDescending = true)
        {
            // URL decode parameters
            if (!string.IsNullOrEmpty(searchTerm))
            {
                searchTerm = HttpUtility.UrlDecode(searchTerm);
            }
            
            if (!string.IsNullOrEmpty(createdByFullName))
            {
                createdByFullName = HttpUtility.UrlDecode(createdByFullName);
            }

            var filter = new EventStatusFilterDto
            {
                SearchTerm = searchTerm,
                CreatedByFullName = createdByFullName,
                CategoryIds = categoryIds,
                Location = location,
                StartFrom = startFrom,
                StartTo = startTo,
                EndFrom = endFrom,
                EndTo = endTo,
                CreatedBy = createdBy,
                SortBy = sortBy,
                SortDescending = sortDescending
            };

            var result = await _eventService.GetApprovedEventsAsync(pagination, filter);
            return Ok(result);
        }

        [HttpGet("rejected")]
        [Authorize(Roles = "Admin,EventManager")]
        public async Task<ActionResult<ApiResponse<PaginatedResponseDto<EventResponseDto>>>> GetRejectedEvents(
            [FromQuery] PaginationRequestDto pagination,
            [FromQuery] string? searchTerm = null,
            [FromQuery] string? createdByFullName = null,
            [FromQuery] List<string>? categoryIds = null,
            [FromQuery] string? location = null,
            [FromQuery] DateTime? startFrom = null,
            [FromQuery] DateTime? startTo = null,
            [FromQuery] DateTime? endFrom = null,
            [FromQuery] DateTime? endTo = null,
            [FromQuery] string? createdBy = null,
            [FromQuery] string? sortBy = "CreatedAt",
            [FromQuery] bool sortDescending = true)
        {
            // URL decode parameters
            if (!string.IsNullOrEmpty(searchTerm))
            {
                searchTerm = HttpUtility.UrlDecode(searchTerm);
            }
            
            if (!string.IsNullOrEmpty(createdByFullName))
            {
                createdByFullName = HttpUtility.UrlDecode(createdByFullName);
            }

            var filter = new EventStatusFilterDto
            {
                SearchTerm = searchTerm,
                CreatedByFullName = createdByFullName,
                CategoryIds = categoryIds,
                Location = location,
                StartFrom = startFrom,
                StartTo = startTo,
                EndFrom = endFrom,
                EndTo = endTo,
                CreatedBy = createdBy,
                SortBy = sortBy,
                SortDescending = sortDescending
            };

            var result = await _eventService.GetRejectedEventsAsync(pagination, filter);
            return Ok(result);
        }

        [HttpGet("category/{categoryId}")]
        public async Task<ActionResult<ApiResponse<PaginatedResponseDto<EventResponseDto>>>> GetEventsByCategory(string categoryId, [FromQuery] PaginationRequestDto pagination)
        {
            var result = await _eventService.GetEventsByCategoryAsync(categoryId, pagination);
            return Ok(result);
        }

        [HttpGet("search")]
        public async Task<ActionResult<ApiResponse<PaginatedResponseDto<EventResponseDto>>>> SearchEvents(
            [FromQuery] string? searchTerm,
            [FromQuery] List<string>? tags,
            [FromQuery] string? location,
            [FromQuery] DateTime? startFrom,
            [FromQuery] DateTime? startTo,
            [FromQuery] List<string>? categoryIds,
            [FromQuery] bool? isApproved,
            [FromQuery] bool? isActive,
            [FromQuery] bool onlyUpcoming = false,
            [FromQuery] PaginationRequestDto pagination = null)
        {
            var criteria = new EventSearchCriteria
            {
                SearchTerm = searchTerm,
                Tags = tags,
                Location = location,
                StartFrom = startFrom,
                StartTo = startTo,
                CategoryIds = categoryIds,
                IsApproved = isApproved,
                IsActive = isActive,
                OnlyUpcoming = onlyUpcoming
            };

            pagination ??= new PaginationRequestDto();
            var result = await _eventService.SearchEventsAsync(criteria, pagination);
            return Ok(result);
        }

        [HttpPost("upload-image")]
        [Authorize(Roles = "Admin,EventManager")]
        public async Task<ActionResult<ApiResponse<string>>> UploadImage(IFormFile file)
        {
            try
            {
                if (file == null || file.Length == 0)
                {
                    return BadRequest(ApiResponse<string>.Fail(400, "No file was uploaded"));
                }

                // Kiểm tra định dạng file
                var extension = Path.GetExtension(file.FileName).ToLower();
                if (!new[] { ".jpg", ".jpeg", ".png", ".gif" }.Contains(extension))
                {
                    return BadRequest(ApiResponse<string>.Fail(400, "Invalid file format. Only jpg, jpeg, png, and gif are allowed."));
                }

                // Đọc file thành mảng byte
                using var memoryStream = new MemoryStream();
                await file.CopyToAsync(memoryStream);
                var fileBytes = memoryStream.ToArray();

                // Convert sang base64 và upload
                var base64String = Convert.ToBase64String(fileBytes);
                var mimeType = file.ContentType;
                var base64FileData = $"data:{mimeType};base64,{base64String}";

                // Tạo tên file với GUID
                var fileName = $"{Guid.NewGuid()}{extension}";
                var imageUrl = await _storageService.UploadEventImageAsync(base64FileData, fileName);

                return Ok(ApiResponse<string>.Success(imageUrl));
            }
            catch (Exception ex)
            {
                return StatusCode(500, ApiResponse<string>.Fail(500, "An error occurred while uploading the file"));
            }
        }

        [HttpDelete("delete-image")]
        [Authorize(Roles = "Admin,EventManager")]
        public async Task<ActionResult<ApiResponse<bool>>> DeleteImage([FromQuery] string imageUrl)
        {
            try
            {
                var success = await _storageService.DeleteNewsImageAsync(imageUrl);
                if (success)
                {
                    return Ok(ApiResponse<bool>.Success(true));
                }
                return NotFound(ApiResponse<bool>.Fail(404, "Image not found"));
            }
            catch (Exception ex)
            {
                return StatusCode(500, ApiResponse<bool>.Fail(500, "An error occurred while deleting the image"));
            }
        }

        [HttpGet]
        public async Task<ActionResult<ApiResponse<PaginatedResponseDto<EventResponseDto>>>> GetAllEvents([FromQuery] PaginationRequestDto pagination)
        {
            var result = await _eventService.GetAllEventsAsync(pagination);
            return Ok(result);
        }

        [HttpGet("canceled")]
        [Authorize(Roles = "Admin,EventManager")]
        public async Task<ActionResult<ApiResponse<PaginatedResponseDto<EventResponseDto>>>> GetCanceledEvents(
            [FromQuery] PaginationRequestDto pagination,
            [FromQuery] string? searchTerm = null,
            [FromQuery] string? createdByFullName = null,
            [FromQuery] List<string>? categoryIds = null,
            [FromQuery] string? location = null,
            [FromQuery] DateTime? startFrom = null,
            [FromQuery] DateTime? startTo = null,
            [FromQuery] DateTime? endFrom = null,
            [FromQuery] DateTime? endTo = null,
            [FromQuery] string? createdBy = null,
            [FromQuery] string? sortBy = "CreatedAt",
            [FromQuery] bool sortDescending = true)
        {
            // URL decode parameters
            if (!string.IsNullOrEmpty(searchTerm))
            {
                searchTerm = HttpUtility.UrlDecode(searchTerm);
            }
            
            if (!string.IsNullOrEmpty(createdByFullName))
            {
                createdByFullName = HttpUtility.UrlDecode(createdByFullName);
            }

            var filter = new EventStatusFilterDto
            {
                SearchTerm = searchTerm,
                CreatedByFullName = createdByFullName,
                CategoryIds = categoryIds,
                Location = location,
                StartFrom = startFrom,
                StartTo = startTo,
                EndFrom = endFrom,
                EndTo = endTo,
                CreatedBy = createdBy,
                SortBy = sortBy,
                SortDescending = sortDescending
            };

            var result = await _eventService.GetCanceledEventsAsync(pagination, filter);
            return Ok(result);
        }

        [HttpGet("account/{accountId}")]
        public async Task<ActionResult<ApiResponse<PaginatedResponseDto<EventResponseDto>>>> GetEventsByAccountId(string accountId, [FromQuery] PaginationRequestDto pagination)
        {
            var result = await _eventService.GetEventsByAccountIdAsync(accountId, pagination);
            return Ok(result);
        }

        [HttpPut("{eventId}")]
        [Authorize(Roles = "Admin,EventManager")]
        public async Task<ActionResult<ApiResponse<EventResponseDto>>> UpdateEvent(
            Guid eventId,
            [FromBody] UpdateEventDto updateEventDto,
            [FromServices] IHubContext<SharedPref.Hubs.NotificationHub> hubContext)
        {
            var accountId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(accountId))
            {
                return BadRequest(ApiResponse<EventResponseDto>.Fail(400, "Invalid token: missing user id"));
            }
            var user = await _eventService.GetUserByAccountId(accountId);
            if (user == null)
            {
                return BadRequest(ApiResponse<EventResponseDto>.Fail(400, "User not found"));
            }
            var userId = user.UserId.ToString();
            var result = await _eventService.UpdateEventAsync(eventId, updateEventDto, userId);
            if (result.Flag)
            {
                await hubContext.Clients.All.SendAsync("OnEventUpdated", result.Data);
            }
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }


        //new
        [HttpPost("{eventId}/add-manager")]
        [Authorize(Roles = "Admin,EventManager")]
        public async Task<ActionResult<ApiResponse<bool>>> AddEventManagerToEvent(
            Guid eventId,
            [FromBody] string newEMId,
            [FromServices] IHubContext<SharedPref.Hubs.NotificationHub> hubContext)
        {
            var eventOwner = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(eventOwner))
            {
                return BadRequest(ApiResponse<bool>.Fail(400, "Invalid token: missing user id"));
            }
            var result = await _eventService.AddEventManagerToEventAsync(eventId, newEMId, eventOwner);
            if (result.Flag)
            {
                await hubContext.Clients.All.SendAsync("OnManagerAdded", new { EventId = eventId, ManagerId = newEMId });
            }
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        [HttpPost("{eventId}/add-collaborator")]
        [Authorize(Roles = "Admin,EventManager")]
        public async Task<ActionResult<ApiResponse<bool>>> AddEventCollaboratorToEvent(
            Guid eventId,
            [FromBody] string newECId,
            [FromServices] IHubContext<SharedPref.Hubs.NotificationHub> hubContext)
        {
            var eventOwner = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(eventOwner))
            {
                return BadRequest(ApiResponse<bool>.Fail(400, "Invalid token: missing user id"));
            }
            var result = await _eventService.AddEventCollaboratorToEventAsync(eventId, newECId, eventOwner);
            if (result.Flag)
            {
                await hubContext.Clients.All.SendAsync("OnCollaboratorAdded", new { EventId = eventId, CollaboratorId = newECId });
            }
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }



        [HttpGet("manager/{accountId}/events")]
        [Authorize(Roles = "Admin,EventManager")]
        public async Task<ActionResult<List<Event>>> GetEventsByEventManager(string accountId)
        {
            var result = await _eventService.GetEventsByEventManagerAsync(accountId);
            return Ok(result);
        }

        // NEW: Get events assigned to collaborator
        [HttpGet("collaborator/my-events")]
        [Authorize(Roles = "Collaborator,Admin")]
        public async Task<ActionResult<ApiResponse<List<EventResponseDto>>>> GetMyAssignedEvents()
        {
            var collaboratorAccountId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(collaboratorAccountId))
            {
                return BadRequest(ApiResponse<List<EventResponseDto>>.Fail(400, "Invalid token: missing user id"));
            }

            var result = await _eventService.GetEventsByCollaboratorAsync(collaboratorAccountId);
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        [HttpGet("{eventId}/collaborators")]
        public async Task<ActionResult<List<EventCollaboratorResponseDto>>> GetEventCollaboratorsByEventId(string eventId)
        {
            var result = await _eventService.GetEventCollaboratorsByEventIdAsync(eventId);
            return Ok(result);
        }

        [HttpGet("{eventId}/managers")]
        public async Task<ActionResult<List<EventManagerResponseDto>>> GetEventManagersByEventId(string eventId)
        {
            var result = await _eventService.GetEventManagersByEventIdAsync(eventId);
            return Ok(result);
        }

        // New endpoints for collaborator management
        [HttpGet("manager/collaborators")]
        [Authorize(Roles = "Admin,EventManager")]
        public async Task<ActionResult<ApiResponse<PaginatedResponseDto<UserResponseDto>>>> GetCollaboratorsByEventManager([FromQuery] PaginationRequestDto pagination)
        {
            var eventManagerId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(eventManagerId))
            {
                return BadRequest(ApiResponse<PaginatedResponseDto<UserResponseDto>>.Fail(400, "Invalid token: missing user id"));
            }

            var result = await _eventService.GetCollaboratorsByEventManagerAsync(eventManagerId, pagination.Page, pagination.PageSize);
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        [HttpGet("manager/{eventManagerId}/collaborators")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponse<PaginatedResponseDto<UserResponseDto>>>> GetCollaboratorsBySpecificEventManager(string eventManagerId, [FromQuery] PaginationRequestDto pagination)
        {
            var result = await _eventService.GetCollaboratorsByEventManagerAsync(eventManagerId, pagination.Page, pagination.PageSize);
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        [HttpDelete("{eventId}/collaborator/{collaboratorAccountId}")]
        [Authorize(Roles = "Admin,EventManager")]
        public async Task<ActionResult<ApiResponse<bool>>> RemoveCollaboratorFromEvent(
            Guid eventId,
            string collaboratorAccountId,
            [FromServices] IHubContext<SharedPref.Hubs.NotificationHub> hubContext)
        {
            var requesterId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(requesterId))
            {
                return BadRequest(ApiResponse<bool>.Fail(400, "Invalid token: missing user id"));
            }
            var result = await _eventService.RemoveCollaboratorFromEventAsync(eventId, collaboratorAccountId, requesterId);
            if (result.Flag)
            {
                await hubContext.Clients.All.SendAsync("OnCollaboratorRemoved", new { EventId = eventId, CollaboratorId = collaboratorAccountId });
            }
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        [HttpDelete("{eventId}/manager/{managerAccountId}")]
        [Authorize(Roles = "Admin,EventManager")]
        public async Task<ActionResult<ApiResponse<bool>>> RemoveEventManagerFromEvent(
            Guid eventId,
            string managerAccountId,
            [FromServices] IHubContext<SharedPref.Hubs.NotificationHub> hubContext)
        {
            var requesterId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(requesterId))
            {
                return BadRequest(ApiResponse<bool>.Fail(400, "Invalid token: missing user id"));
            }
            var result = await _eventService.RemoveEventManagerFromEventAsync(eventId, managerAccountId, requesterId);
            if (result.Flag)
            {
                await hubContext.Clients.All.SendAsync("OnManagerRemoved", new { EventId = eventId, ManagerId = managerAccountId });
            }
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }



        [HttpGet("collaborator/{ecId}/details")]
        [Authorize(Roles = "Admin,EventManager")]
        public async Task<ActionResult<ApiResponse<EventCollaboratorResponseDto>>> GetEventCollaboratorByECId(string ecId)
        {
            var result = await _eventService.GetEventCollaboratorByECIdAsync(ecId);
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        // ✅ NEW: Send notification to event participants
        [HttpPost("{eventId}/send-notification")]
        [Authorize(Roles = "Admin,EventManager")]
        public async Task<ActionResult<ApiResponse<SendNotificationResponseDto>>> SendEventNotification(
            Guid eventId,
            [FromBody] SendNotificationDto notificationDto,
            [FromServices] IHubContext<SharedPref.Hubs.NotificationHub> hubContext)
        {
            var senderId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(senderId))
            {
                return BadRequest(ApiResponse<SendNotificationResponseDto>.Fail(400, "Invalid token: missing user id"));
            }
            var result = await _eventService.SendEventNotificationAsync(eventId, notificationDto, senderId);
            if (result.Flag)
            {
                await hubContext.Clients.All.SendAsync("OnEventNotificationSent", new { EventId = eventId, Notification = notificationDto });
            }
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        // ✅ NEW: Get email history for event
        [HttpGet("{eventId}/email-history")]
        [Authorize(Roles = "Admin,EventManager")]
        public async Task<ActionResult<ApiResponse<List<EmailLogDto>>>> GetEventEmailHistory(Guid eventId, [FromQuery] PaginationRequestDto pagination)
        {
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userId))
            {
                return BadRequest(ApiResponse<List<EmailLogDto>>.Fail(400, "Invalid token: missing user id"));
            }

            var result = await _eventService.GetEventEmailHistoryAsync(eventId, pagination);
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        [HttpGet("report/pending")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponse<List<ReportResponseDto>>>> GetPendingReports()
        {
            var result = await _eventService.GetReportsByStatusAsync("Pending");
            return Ok(result);
        }

        [HttpGet("report/approved")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponse<List<ReportResponseDto>>>> GetApprovedReports()
        {
            var result = await _eventService.GetReportsByStatusAsync("Approved");
            return Ok(result);
        }

        [HttpGet("report/rejected")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponse<List<ReportResponseDto>>>> GetRejectedReports()
        {
            var result = await _eventService.GetReportsByStatusAsync("Rejected");
            return Ok(result);
        }

        [HttpDelete("{eventId}")]
        [Authorize(Roles = "Admin,EventManager")]
        public async Task<ActionResult<ApiResponse<bool>>> DeleteEvent(
            Guid eventId,
            [FromServices] IHubContext<SharedPref.Hubs.NotificationHub> hubContext)
        {
            var accountId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            var isAdmin = User.IsInRole("Admin");
            if (string.IsNullOrEmpty(accountId))
            {
                return BadRequest(ApiResponse<bool>.Fail(400, "Invalid token: missing user id"));
            }
            var user = await _eventService.GetUserByAccountId(accountId);
            if (user == null)
            {
                return BadRequest(ApiResponse<bool>.Fail(400, "User not found"));
            }
            var userId = user.UserId.ToString();
            var result = await _eventService.DeleteEventWithDependenciesAsync(eventId, userId, isAdmin);
            if (result.Flag)
            {
                await hubContext.Clients.All.SendAsync("OnEventDeleted", new { EventId = eventId });
            }
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        [HttpPut("{eventId}/hide")]
        [Authorize(Roles = "Admin,EventManager")]
        public async Task<ActionResult<ApiResponse<EventResponseDto>>> HideEvent(
            Guid eventId,
            [FromServices] IHubContext<SharedPref.Hubs.NotificationHub> hubContext)
        {
            var accountId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(accountId))
            {
                return BadRequest(ApiResponse<EventResponseDto>.Fail(400, "Invalid token: missing account id"));
            }
            var user = await _eventService.GetUserByAccountId(accountId);
            if (user == null)
            {
                return BadRequest(ApiResponse<EventResponseDto>.Fail(400, "User not found for this account id"));
            }
            var userId = user.UserId.ToString();
            var result = await _eventService.HideEventAsync(eventId, userId);
            if (result.Flag)
            {
                await hubContext.Clients.All.SendAsync("OnEventHidden", new { EventId = eventId });
            }
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        [HttpPut("{eventId}/show")]
        [Authorize(Roles = "Admin,EventManager")]
        public async Task<ActionResult<ApiResponse<EventResponseDto>>> ShowEvent(
            Guid eventId,
            [FromServices] IHubContext<SharedPref.Hubs.NotificationHub> hubContext)
        {
            var accountId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(accountId))
            {
                return BadRequest(ApiResponse<EventResponseDto>.Fail(400, "Invalid token: missing account id"));
            }
            var user = await _eventService.GetUserByAccountId(accountId);
            if (user == null)
            {
                return BadRequest(ApiResponse<EventResponseDto>.Fail(400, "User not found for this account id"));
            }
            var userId = user.UserId.ToString();
            var result = await _eventService.ShowEventAsync(eventId, userId);
            if (result.Flag)
            {
                await hubContext.Clients.All.SendAsync("OnEventShown", new { EventId = eventId });
            }
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        [HttpGet("home")]
        [AllowAnonymous]
        public async Task<ActionResult<ApiResponse<PaginatedResponseDto<EventResponseDto>>>> GetHomeEvents(
            [FromQuery] PaginationRequestDto pagination,
            [FromQuery] string? searchTerm = null,
            [FromQuery] string? createdByFullName = null,
            [FromQuery] List<string>? categoryIds = null,
            [FromQuery] string? location = null,
            [FromQuery] bool onlyUpcoming = false,
            [FromQuery] string? sortBy = "StartAt",
            [FromQuery] bool sortDescending = false)
        {
            
            if (!string.IsNullOrEmpty(searchTerm))
            {
                // URL decode searchTerm
                var decodedTerm = HttpUtility.UrlDecode(searchTerm);
                if (decodedTerm != searchTerm)
                {
                    searchTerm = decodedTerm;
                }
            }
            
            if (!string.IsNullOrEmpty(createdByFullName))
            {
                // URL decode createdByFullName
                var decodedFullName = HttpUtility.UrlDecode(createdByFullName);
                if (decodedFullName != createdByFullName)
                {
                    createdByFullName = decodedFullName;
                }
            }

            var filter = new HomeEventsFilterDto
            {
                SearchTerm = searchTerm,
                CreatedByFullName = createdByFullName,
                CategoryIds = categoryIds,
                Location = location,
                OnlyUpcoming = onlyUpcoming,
                SortBy = sortBy,
                SortDescending = sortDescending
            };

            var result = await _eventService.GetHomeEventsAsync(pagination, filter);
            return Ok(result);
        }

        [HttpPost("{eventId}/increment-sold-tickets")]
        [Authorize(Roles = "Admin,EventManager")]
        public async Task<ActionResult<ApiResponse<bool>>> IncrementSoldTicketsCount(
            Guid eventId,
            [FromServices] IHubContext<SharedPref.Hubs.NotificationHub> hubContext,
            [FromQuery] int incrementAmount = 1)
        {
            var result = await _eventService.IncrementSoldTicketsCountAsync(eventId, incrementAmount);
            if (result.Flag)
            {
                await hubContext.Clients.All.SendAsync("OnTicketSoldIncremented", new { EventId = eventId, Amount = incrementAmount });
            }
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        [HttpPost("{eventId}/decrement-sold-tickets")]
        [Authorize(Roles = "Admin,EventManager")]
        public async Task<ActionResult<ApiResponse<bool>>> DecrementSoldTicketsCount(
            Guid eventId,
            [FromServices] IHubContext<SharedPref.Hubs.NotificationHub> hubContext,
            [FromQuery] int decrementAmount = 1)
        {
            var result = await _eventService.DecrementSoldTicketsCountAsync(eventId, decrementAmount);
            if (result.Flag)
            {
                await hubContext.Clients.All.SendAsync("OnTicketSoldDecremented", new { EventId = eventId, Amount = decrementAmount });
            }
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        [HttpGet("{eventId}/can-delete")]
        [Authorize(Roles = "Admin,EventManager")]
        public async Task<ActionResult<ApiResponse<(bool CanDelete, string? ErrorMessage)>>> CanDeleteEvent(Guid eventId)
        {
            var result = await _eventService.CanDeleteEventAsync(eventId);
            return Ok(result);
        }

        [HttpPost("test-realtime")]
        [AllowAnonymous]
        public async Task<IActionResult> TestRealtime([FromServices] IHubContext<SharedPref.Hubs.NotificationHub> hubContext)
        {
            await hubContext.Clients.All.SendAsync("EventChanged", new { message = "Test realtime from EventService!", time = DateTime.UtcNow });
            return Ok(new { success = true });
        }

        // NEW: Global search endpoint for both Event and News
        [HttpGet("global-search")]
        [AllowAnonymous]
        public async Task<ActionResult<ApiResponse<List<SearchResultDto>>>> GlobalSearch([FromQuery] string searchTerm)
        {
            //if (string.IsNullOrWhiteSpace(searchTerm))
            //{
            //    return BadRequest(ApiResponse<List<SearchResultDto>>.Fail(400, "Search term is required"));
            //}

            var result = await _eventService.GlobalSearchAsync(searchTerm);
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        // NEW: Recommend events for user (AI service)
        [HttpGet("recommend")]
        [Authorize]
        public async Task<ActionResult<ApiResponse<List<EventResponseDto>>>> RecommendEvents()
        {
            try
            {
                var subClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(subClaim))
                {
                    return ApiResponse<List<EventResponseDto>>.Fail(401, "UserId is required");
                }

                if (!Guid.TryParse(subClaim, out Guid customerId))
                {
                    return ApiResponse<List<EventResponseDto>>.Fail(400,"Invalid token: user id is not a valid GUID");
                }

                var accountId = customerId.ToString();
                var aiServiceUrl = "https://lovely-integral-buck.ngrok-free.app/ai/recommend";
                using var httpClient = new HttpClient();
                httpClient.Timeout = TimeSpan.FromSeconds(30);
                //var temp = "43c60212-75a6-4ba2-ab65-fb3391169a32";
                var aiRequest = new { account_id = accountId };
                var content = new StringContent(JsonSerializer.Serialize(aiRequest), System.Text.Encoding.UTF8, "application/json");
                var response = await httpClient.PostAsync(aiServiceUrl, content);
                var jsonResponse = await response.Content.ReadAsStringAsync();
                if (response.IsSuccessStatusCode)
                {
                    var aiResponse = JsonSerializer.Deserialize<AiRecommendResponse>(jsonResponse, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                    return Ok(ApiResponse<List<EventResponseDto>>.Success(aiResponse?.Recommendations));
                }
                else
                {
                    return StatusCode((int)response.StatusCode, ApiResponse<List<EventResponseDto>>.Fail((int)response.StatusCode, $"AI service error: {jsonResponse}"));
                }
            }
            catch (HttpRequestException)
            {
                return StatusCode(503, ApiResponse<List<EventResponseDto>>.Fail(503, "AI service not responding"));
            }
            catch (JsonException)
            {
                return StatusCode(500, ApiResponse<List<EventResponseDto>>.Fail(500, "Error parsing AI service response"));
            }
            catch (Exception)
            {
                return StatusCode(500, ApiResponse<List<EventResponseDto>>.Fail(500, "An error occurred while recommending events"));
            }
        }

        private class AiRecommendResponse
        {
            public string Account_Id { get; set; }
            public List<EventResponseDto> Recommendations { get; set; }
        }

        [HttpGet("suggest-quantity")]
        [Authorize]
        public async Task<ActionResult<ApiResponse<SuggestQuantityResponseDto>>> SuggestQuantity([FromQuery] string eventId)
        {
            try
            {
                var subClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(subClaim))
                {
                    return ApiResponse<SuggestQuantityResponseDto>.Fail(401, "Unauthorized: Missing user id in token");
                }
                if (string.IsNullOrEmpty(eventId))
                {
                    return ApiResponse<SuggestQuantityResponseDto>.Fail(400, "eventId is required");
                }
                var aiServiceUrl = "https://lovely-integral-buck.ngrok-free.app/ai/suggest-quantity";
                using var httpClient = new HttpClient();
                httpClient.Timeout = TimeSpan.FromSeconds(30);
                var aiRequest = new { eventId = eventId };
                var content = new System.Net.Http.StringContent(System.Text.Json.JsonSerializer.Serialize(aiRequest), System.Text.Encoding.UTF8, "application/json");
                var response = await httpClient.PostAsync(aiServiceUrl, content);
                var jsonResponse = await response.Content.ReadAsStringAsync();
                if (response.IsSuccessStatusCode)
                {
                    var resultObj = System.Text.Json.JsonSerializer.Deserialize<SuggestQuantityResponseDto>(jsonResponse, new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                    return Ok(ApiResponse<SuggestQuantityResponseDto>.Success(resultObj));
                }
                else
                {
                    return StatusCode((int)response.StatusCode, ApiResponse<SuggestQuantityResponseDto>.Fail((int)response.StatusCode, $"AI service error: {jsonResponse}"));
                }
            }
            catch (HttpRequestException)
            {
                return StatusCode(503, ApiResponse<SuggestQuantityResponseDto>.Fail(503, "AI service not responding"));
            }
            catch (System.Text.Json.JsonException)
            {
                return StatusCode(500, ApiResponse<SuggestQuantityResponseDto>.Fail(500, "Error parsing AI service response"));
            }
            catch (Exception)
            {
                return StatusCode(500, ApiResponse<SuggestQuantityResponseDto>.Fail(500, "An error occurred while suggesting quantity"));
            }
        }

        /// <summary>
        /// Get collaborator static dashboard (tổng số event, ongoing, upcoming, completed, check-in)
        /// </summary>
        [HttpGet("collaborator/static")]
        public async Task<IActionResult> GetCollaboratorStatic([FromQuery] string userId, [FromServices] IHubContext<NotificationHub> hubContext = null)
        {
            // Gọi service để lấy số liệu
            var result = await _eventService.GetCollaboratorStaticAsync(userId);
            if (result.Flag)
            {
                // Push realtime nếu có hubContext
                if (hubContext != null)
                {
                    await hubContext.Clients.Group(userId).SendAsync("OnCollaboratorStaticChanged", result.Data);
                }
                return Ok(result.Data);
            }
            return StatusCode(500, result.Message);
        }

        [HttpGet("completedEvents")]
        [Authorize]
        public async Task<ActionResult<ApiResponse<PaginatedResponseDto<EventResponseDto>>>> GetCompletedEvents(
            [FromQuery] PaginationRequestDto pagination,
            [FromQuery] string? searchTerm = null,
            [FromQuery] string? createdByFullName = null,
            [FromQuery] List<string>? categoryIds = null,
            [FromQuery] string? location = null,
            [FromQuery] DateTime? startFrom = null,
            [FromQuery] DateTime? startTo = null,
            [FromQuery] DateTime? endFrom = null,
            [FromQuery] DateTime? endTo = null,
            [FromQuery] string? createdBy = null,
            [FromQuery] string? sortBy = "CreatedAt",
            [FromQuery] bool sortDescending = true)
        {
            var role = User.FindFirst(ClaimTypes.Role)?.Value;
            var subClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(subClaim))
            {
                return ApiResponse<PaginatedResponseDto<EventResponseDto>>.Fail(401, "Unauthorized: Missing user id in token");
            }

            // URL decode parameters
            if (!string.IsNullOrEmpty(searchTerm))
            {
                searchTerm = HttpUtility.UrlDecode(searchTerm);
            }
            
            if (!string.IsNullOrEmpty(createdByFullName))
            {
                createdByFullName = HttpUtility.UrlDecode(createdByFullName);
            }

            var filter = new EventStatusFilterDto
            {
                SearchTerm = searchTerm,
                CreatedByFullName = createdByFullName,
                CategoryIds = categoryIds,
                Location = location,
                StartFrom = startFrom,
                StartTo = startTo,
                EndFrom = endFrom,
                EndTo = endTo,
                CreatedBy = createdBy,
                SortBy = sortBy,
                SortDescending = sortDescending
            };

            if (role == "Admin")
            {
                var result = await _eventService.GetCompletedEventsAsync(pagination, filter);
                return Ok(result);
            }
            else if (role == "EventManager")
            {
                var user = await _eventService.GetUserByAccountId(subClaim);
                if (user == null)
                {
                    return BadRequest(ApiResponse<PaginatedResponseDto<EventResponseDto>>.Fail(400, "User not found"));
                }
                var userId = user.UserId.ToString();
                var result = await _eventService.GetCompletedEventsByUserAsync(userId, pagination);
                return Ok(result);
            }
            else
            {
                return BadRequest(ApiResponse<PaginatedResponseDto<EventResponseDto>>.Fail(403, "Forbidden: You do not have permission to access this resource"));
            }
        }
    }
} 