using Microsoft.AspNetCore.Mvc;
using ChatService.Application.DTOs;
using ChatService.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using Microsoft.AspNetCore.SignalR;
using ChatService.API.Hubs;

namespace ChatService.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class ChatMessageController : ControllerBase
    {
        private readonly IChatMessageService _chatMessageService;
        private readonly IHubContext<ChatHub> _chatHubContext;

        public ChatMessageController(IChatMessageService chatMessageService, IHubContext<ChatHub> chatHubContext)
        {
            _chatMessageService = chatMessageService;
            _chatHubContext = chatHubContext;
        }

        // Gửi tin nhắn mới vào phòng chat
        [HttpPost]
        public async Task<ActionResult<ChatMessageDto>> SendMessage([FromBody] CreateMessageDto createDto)
        {
            // createDto đã có MentionedUserIds và Attachments
            var result = await _chatMessageService.SendMessageAsync(createDto);
            // Broadcast qua SignalR
            await _chatHubContext.Clients.Group(createDto.RoomId).SendAsync("ReceiveMessage", result);
            return Ok(result);
        }

        // Lấy danh sách tin nhắn của phòng (có phân trang)
        [HttpGet("room/{roomId}")]
        public async Task<ActionResult<PaginatedResponseDto<ChatMessageDto>>> GetRoomMessages(string roomId, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
        {
            var pagination = new PaginationDto { Page = page, PageSize = pageSize };
            var result = await _chatMessageService.GetRoomMessagesAsync(roomId, pagination);
            return Ok(result);
        }

        // Lấy chi tiết một tin nhắn
        [HttpGet("{messageId}")]
        public async Task<ActionResult<ChatMessageDto>> GetMessage(string messageId)
        {
            var result = await _chatMessageService.GetMessageByIdAsync(messageId);
            return Ok(result);
        }
    }
} 