using Microsoft.AspNetCore.Mvc;
using ChatService.Application.DTOs;
using ChatService.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using Microsoft.AspNetCore.SignalR;
using ChatService.API.Hubs;
using ChatService.Infrastructure.Services;

namespace ChatService.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class ChatMessageController : ControllerBase
    {
        private readonly IChatMessageService _chatMessageService;
        private readonly IHubContext<ChatHub> _chatHubContext;
        private readonly IUserSyncService _userSyncService;
        private readonly IAIService _aiService;

        public ChatMessageController(IChatMessageService chatMessageService, IHubContext<ChatHub> chatHubContext, IUserSyncService userSyncService, IAIService aiService)
        {
            _chatMessageService = chatMessageService;
            _chatHubContext = chatHubContext;
            _userSyncService = userSyncService;
            _aiService = aiService;
        }

        // Gửi tin nhắn mới vào phòng chat
        [HttpPost]
        public async Task<ActionResult<ChatMessageDto>> SendMessage([FromBody] CreateMessageDto createDto)
        {
            try
            {
                Console.WriteLine($"[SendMessage] Received request with payload: {System.Text.Json.JsonSerializer.Serialize(createDto)}");
                
                // Check model validation
                if (!ModelState.IsValid)
                {
                    Console.WriteLine("[SendMessage] ERROR: Model validation failed");
                    foreach (var error in ModelState)
                    {
                        Console.WriteLine($"[SendMessage] Validation error - {error.Key}: {string.Join(", ", error.Value.Errors.Select(e => e.ErrorMessage))}");
                    }
                    return BadRequest(ModelState);
                }
                
                // Lấy AccountId từ JWT token
                var accountId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                Console.WriteLine($"[SendMessage] AccountId from JWT: {accountId}");
                
                if (string.IsNullOrEmpty(accountId))
                {
                    Console.WriteLine("[SendMessage] ERROR: Invalid token - missing account ID");
                    return BadRequest("Invalid token: missing account ID");
                }

                // Chuyển đổi AccountId sang UserId
                Console.WriteLine($"[SendMessage] Looking up user for AccountId: {accountId}");
                var chatUser = await _userSyncService.GetChatUserByAccountIdAsync(accountId);
                Console.WriteLine($"[SendMessage] ChatUser lookup result: {(chatUser != null ? $"Found UserId: {chatUser.UserId}" : "NOT FOUND")}");
                
                if (chatUser == null)
                {
                    Console.WriteLine($"[SendMessage] ERROR: User not found for account ID: {accountId}");
                    return BadRequest($"User not found for account ID: {accountId}");
                }

                // Cập nhật createDto với UserId đúng
                createDto.SenderUserId = chatUser.UserId;
                Console.WriteLine($"[SendMessage] Updated createDto.SenderUserId to: {createDto.SenderUserId}");

                // createDto đã có MentionedUserIds và Attachments
                Console.WriteLine("[SendMessage] Calling SendMessageAsync...");
                var result = await _chatMessageService.SendMessageAsync(createDto);
                Console.WriteLine($"[SendMessage] SendMessageAsync completed successfully. Result ID: {result.Id}");
                
                // Broadcast qua SignalR
                Console.WriteLine($"[SendMessage] Broadcasting message to room: {createDto.RoomId}");
                Console.WriteLine($"[SendMessage] Message content: {result.Content}");
                Console.WriteLine($"[SendMessage] Message ID: {result.Id}");
                Console.WriteLine($"[SendMessage] Sender: {result.SenderUserName} ({result.SenderUserId})");
                
                await _chatHubContext.Clients.Group(createDto.RoomId).SendAsync("ReceiveMessage", result);
                Console.WriteLine("[SendMessage] SignalR broadcast completed");
                
                return Ok(result);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[SendMessage] EXCEPTION: {ex.Message}");
                Console.WriteLine($"[SendMessage] STACK TRACE: {ex.StackTrace}");
                return BadRequest($"Error sending message: {ex.Message}");
            }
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

        // Đánh dấu tin nhắn trong phòng là đã đọc
        [HttpPost("/api/chat/rooms/{roomId}/mark-read")]
        public async Task<ActionResult> MarkRoomMessagesAsRead(string roomId)
        {
            // Lấy AccountId từ JWT token
            var accountId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(accountId))
            {
                return BadRequest("Invalid token: missing account ID");
            }

            // Chuyển đổi AccountId sang UserId
            var chatUser = await _userSyncService.GetChatUserByAccountIdAsync(accountId);
            if (chatUser == null)
            {
                return BadRequest($"User not found for account ID: {accountId}");
            }

            try
            {
                // Mark messages as read for this user
                var success = await _chatMessageService.MarkRoomMessagesAsReadAsync(roomId, chatUser.UserId);
                
                if (success)
                {
                    return Ok(new { message = "Messages marked as read", roomId, userId = chatUser.UserId });
                }
                else
                {
                    return BadRequest("Failed to mark messages as read");
                }
            }
            catch (Exception ex)
            {
                return BadRequest($"Failed to mark messages as read: {ex.Message}");
            }
        }

        // Xóa tin nhắn (soft delete - chỉ đổi IsDeleted = true)
        [HttpDelete("{messageId}")]
        public async Task<ActionResult> DeleteMessage(string messageId)
        {
            try
            {
                // Lấy AccountId từ JWT token
                var accountId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(accountId))
                {
                    return BadRequest("Invalid token: missing account ID");
                }

                // Chuyển đổi AccountId sang UserId
                var chatUser = await _userSyncService.GetChatUserByAccountIdAsync(accountId);
                if (chatUser == null)
                {
                    return BadRequest($"User not found for account ID: {accountId}");
                }

                Console.WriteLine($"[DeleteMessage] User {chatUser.UserId} attempting to delete message {messageId}");
                
                var result = await _chatMessageService.DeleteMessageAsync(messageId, chatUser.UserId);
                
                if (result)
                {
                    Console.WriteLine($"[DeleteMessage] Message {messageId} deleted successfully");
                    
                    // Broadcast qua SignalR để cập nhật UI real-time
                    var deletedMessage = await _chatMessageService.GetMessageByIdAsync(messageId);
                    await _chatHubContext.Clients.Group(deletedMessage.RoomId).SendAsync("MessageDeleted", new { messageId, deletedBy = chatUser.UserId });
                    
                    return Ok(new { message = "Message deleted successfully", messageId });
                }
                else
                {
                    return NotFound("Message not found");
                }
            }
            catch (UnauthorizedAccessException ex)
            {
                Console.WriteLine($"[DeleteMessage] Unauthorized: {ex.Message}");
                return Forbid(ex.Message);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[DeleteMessage] Error: {ex.Message}");
                return BadRequest($"Error deleting message: {ex.Message}");
            }
        }

        // Cập nhật tin nhắn
        [HttpPut("{messageId}")]
        public async Task<ActionResult<ChatMessageDto>> UpdateMessage(string messageId, [FromBody] UpdateMessageDto updateDto)
        {
            try
            {
                // Lấy AccountId từ JWT token
                var accountId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(accountId))
                {
                    return BadRequest("Invalid token: missing account ID");
                }

                // Chuyển đổi AccountId sang UserId
                var chatUser = await _userSyncService.GetChatUserByAccountIdAsync(accountId);
                if (chatUser == null)
                {
                    return BadRequest($"User not found for account ID: {accountId}");
                }

                Console.WriteLine($"[UpdateMessage] User {chatUser.UserId} attempting to update message {messageId}");
                
                var result = await _chatMessageService.UpdateMessageAsync(messageId, updateDto, chatUser.UserId);
                
                Console.WriteLine($"[UpdateMessage] Message {messageId} updated successfully");
                
                // Broadcast qua SignalR để cập nhật UI real-time
                await _chatHubContext.Clients.Group(result.RoomId).SendAsync("MessageUpdated", result);
                
                return Ok(result);
            }
            catch (UnauthorizedAccessException ex)
            {
                Console.WriteLine($"[UpdateMessage] Unauthorized: {ex.Message}");
                return Forbid(ex.Message);
            }
            catch (ArgumentException ex)
            {
                Console.WriteLine($"[UpdateMessage] Not found: {ex.Message}");
                return NotFound(ex.Message);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[UpdateMessage] Error: {ex.Message}");
                return BadRequest($"Error updating message: {ex.Message}");
            }
        }

        /// <summary>
        /// Process AI chat request and get intelligent response
        /// </summary>
        /// <param name="request">Chat request containing user question, optional event context and room ID</param>
        /// <returns>AI-generated response with answer, sources and timestamp</returns>
        /// <response code="200">Successfully processed AI chat request</response>
        /// <response code="400">Invalid request - missing question or authentication issues</response>
        /// <response code="401">Unauthorized - invalid or missing JWT token</response>
        /// <response code="503">AI service temporarily unavailable</response>
        /// <remarks>
        /// Sample request:
        ///
        ///     POST /api/chatmessage/ai-chat
        ///     {
        ///        "question": "What time does the event start?",
        ///        "eventId": "507f1f77bcf86cd799439011",
        ///        "roomId": "room_12345"
        ///     }
        ///
        /// Sample response:
        ///
        ///     {
        ///        "question": "What time does the event start?",
        ///        "answer": "The event starts at 7:00 PM on Saturday.",
        ///        "sources": ["Event Description", "Schedule Document"],
        ///        "timestamp": "2025-01-23T10:30:00Z"
        ///     }
        ///
        /// </remarks>
        [HttpPost("ai-chat")]
        [ProducesResponseType(typeof(object), 200)]
        [ProducesResponseType(typeof(string), 400)]
        [ProducesResponseType(401)]
        [ProducesResponseType(503)]
        public async Task<ActionResult> ProcessAIChat([FromBody] AIChatRequestDto request)
        {
            try
            {
                // Validate request
                if (string.IsNullOrEmpty(request.Question))
                {
                    return BadRequest("Question is required");
                }

                // Lấy AccountId từ JWT token
                var accountId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(accountId))
                {
                    return BadRequest("Invalid token: missing account ID");
                }

                // Chuyển đổi AccountId sang UserId
                var chatUser = await _userSyncService.GetChatUserByAccountIdAsync(accountId);
                if (chatUser == null)
                {
                    return BadRequest($"User not found for account ID: {accountId}");
                }

                Console.WriteLine($"[AI Chat] User {chatUser.UserId} asking: {request.Question}");

                // Lưu câu hỏi của user vào database (nếu có roomId)
                if (!string.IsNullOrEmpty(request.RoomId))
                {
                    var userMessageDto = new CreateMessageDto
                    {
                        RoomId = request.RoomId,
                        SenderUserId = chatUser.UserId, // User's ID
                        Content = request.Question,
                        Type = 0 // Text message type
                    };

                    try
                    {
                        var userMessage = await _chatMessageService.SendMessageAsync(userMessageDto);
                        
                        // Broadcast user question qua SignalR cho real-time update
                        await _chatHubContext.Clients.Group(request.RoomId).SendAsync("ReceiveMessage", userMessage);
                        Console.WriteLine($"[AI Chat] User message saved and broadcasted to room {request.RoomId}");
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"[AI Chat] Warning: Could not save user message to room: {ex.Message}");
                        // Continue execution even if saving user message fails
                    }
                }

                // Gọi AI service để xử lý câu hỏi với streaming support
                var aiResponse = await _aiService.ProcessChatRequestAsync(request.Question, request.EventId);

                if (aiResponse == null)
                {
                    return BadRequest("AI service is currently unavailable");
                }

                Console.WriteLine($"[AI Chat] AI Response received for user {chatUser.UserId} - Length: {aiResponse.Answer?.Length ?? 0}");

                // Lưu tin nhắn AI response vào database (nếu có roomId)
                if (!string.IsNullOrEmpty(request.RoomId))
                {
                    var aiMessageDto = new CreateMessageDto
                    {
                        RoomId = request.RoomId,
                        SenderUserId = "system-ai-bot", // Special system user ID for AI bot
                        Content = aiResponse.Answer ?? "Xin lỗi, tôi không thể trả lời câu hỏi này.", // Lưu trực tiếp câu trả lời AI không có format đặc biệt
                        Type = 0 // Text message type
                    };

                    try
                    {
                        var aiMessage = await _chatMessageService.SendMessageAsync(aiMessageDto);
                        
                        // Broadcast AI response qua SignalR cho real-time update
                        await _chatHubContext.Clients.Group(request.RoomId).SendAsync("ReceiveMessage", aiMessage);
                        Console.WriteLine($"[AI Chat] AI message saved and broadcasted to room {request.RoomId}");
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"[AI Chat] Warning: Could not save AI message to room: {ex.Message}");
                        // Continue execution even if saving to chat fails
                    }
                }

                return Ok(new
                {
                    question = request.Question,
                    answer = aiResponse.Answer,
                    sources = aiResponse.Sources,
                    timestamp = DateTime.UtcNow,
                    isStreaming = true // Indicate this response was processed with streaming
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[AI Chat] Error: {ex.Message}");
                return BadRequest($"Error processing AI chat: {ex.Message}");
            }
        }

        /// <summary>
        /// Process AI chat request with real-time streaming using Server-Sent Events
        /// </summary>
        /// <param name="request">Chat request with question, eventId, and roomId</param>
        /// <returns>Streaming AI response</returns>
        /// <response code="200">Success - returns streaming AI response</response>
        /// <response code="400">Bad request - missing required fields or invalid data</response>
        /// <response code="401">Unauthorized - invalid or missing JWT token</response>
        /// <response code="503">AI service temporarily unavailable</response>
        [HttpPost("ai-chat-stream")]
        [ProducesResponseType(200)]
        [ProducesResponseType(typeof(string), 400)]
        [ProducesResponseType(401)]
        [ProducesResponseType(503)]
        public async Task<ActionResult> ProcessAIChatStream([FromBody] AIChatRequestDto request)
        {
            try
            {
                // Validate request
                if (string.IsNullOrEmpty(request.Question))
                {
                    return BadRequest("Question is required");
                }

                // Lấy AccountId từ JWT token
                var accountId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(accountId))
                {
                    return BadRequest("Invalid token: missing account ID");
                }

                // Chuyển đổi AccountId sang UserId
                var chatUser = await _userSyncService.GetChatUserByAccountIdAsync(accountId);
                if (chatUser == null)
                {
                    return BadRequest($"User not found for account ID: {accountId}");
                }

                Console.WriteLine($"[AI Chat Stream] User {chatUser.UserId} asking: {request.Question}");

                // Set response headers cho Server-Sent Events
                Response.Headers["Content-Type"] = "text/event-stream";
                Response.Headers["Cache-Control"] = "no-cache";
                Response.Headers["Connection"] = "keep-alive";
                Response.Headers["Access-Control-Allow-Origin"] = "*";

                // Gọi AI service và stream response
                await StreamAIResponseAsync(request, chatUser.UserId);

                return new EmptyResult();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[AI Chat Stream] Error: {ex.Message}");
                return BadRequest($"Error processing AI chat stream: {ex.Message}");
            }
        }

        private async Task StreamAIResponseAsync(AIChatRequestDto request, string userId)
        {
            try
            {
                // Send initial event
                await WriteSSEEvent("start", new { message = "AI is processing your question...", userId = userId });

                // Save user question to chat room first (if roomId provided)
                if (!string.IsNullOrEmpty(request.RoomId))
                {
                    var userMessageDto = new CreateMessageDto
                    {
                        RoomId = request.RoomId,
                        SenderUserId = userId, // User's ID
                        Content = request.Question,
                        Type = 0 // Text message type
                    };

                    try
                    {
                        var userMessage = await _chatMessageService.SendMessageAsync(userMessageDto);
                        await _chatHubContext.Clients.Group(request.RoomId).SendAsync("ReceiveMessage", userMessage);
                        
                        await WriteSSEEvent("user_saved", new { message = "User question saved to chat room", roomId = request.RoomId });
                    }
                    catch (Exception ex)
                    {
                        await WriteSSEEvent("warning", new { message = $"Could not save user question: {ex.Message}" });
                    }
                }

                // Process AI request
                var aiResponse = await _aiService.ProcessChatRequestAsync(request.Question, request.EventId);

                if (aiResponse == null)
                {
                    await WriteSSEEvent("error", new { message = "AI service is currently unavailable" });
                    return;
                }

                // Stream the complete response (in real implementation, this would be chunked)
                await WriteSSEEvent("response", new { 
                    answer = aiResponse.Answer, 
                    sources = aiResponse.Sources,
                    timestamp = DateTime.UtcNow 
                });

                // Save AI response to chat room if roomId provided
                if (!string.IsNullOrEmpty(request.RoomId))
                {
                    var aiMessageDto = new CreateMessageDto
                    {
                        RoomId = request.RoomId,
                        SenderUserId = "system-ai-bot",
                        Content = aiResponse.Answer ?? "Xin lỗi, tôi không thể trả lời câu hỏi này.", // Lưu trực tiếp câu trả lời AI
                        Type = 0
                    };

                    try
                    {
                        var aiMessage = await _chatMessageService.SendMessageAsync(aiMessageDto);
                        await _chatHubContext.Clients.Group(request.RoomId).SendAsync("ReceiveMessage", aiMessage);
                        
                        await WriteSSEEvent("ai_saved", new { message = "AI response saved to chat room", roomId = request.RoomId });
                    }
                    catch (Exception ex)
                    {
                        await WriteSSEEvent("warning", new { message = $"Could not save AI response to chat room: {ex.Message}" });
                    }
                }

                // Send completion event
                await WriteSSEEvent("complete", new { message = "AI response completed" });
            }
            catch (Exception ex)
            {
                await WriteSSEEvent("error", new { message = ex.Message });
            }
        }

        private async Task WriteSSEEvent(string eventType, object data)
        {
            var jsonData = System.Text.Json.JsonSerializer.Serialize(data);
            var sseEvent = $"event: {eventType}\ndata: {jsonData}\n\n";
            
            await Response.WriteAsync(sseEvent);
            await Response.Body.FlushAsync();
        }

        /// <summary>
        /// Ingest event knowledge into AI knowledge base
        /// </summary>
        /// <param name="eventId">The unique identifier of the event to process</param>
        /// <param name="request">Request containing event description and details for knowledge ingestion</param>
        /// <returns>Success confirmation with event ID</returns>
        /// <response code="200">Successfully ingested event knowledge into AI system</response>
        /// <response code="400">Invalid request - missing event description or ingestion failed</response>
        /// <response code="401">Unauthorized - invalid or missing JWT token</response>
        /// <response code="503">AI service temporarily unavailable</response>
        /// <remarks>
        /// Sample request:
        ///
        ///     POST /api/chatmessage/ai-ingest/507f1f77bcf86cd799439011
        ///     {
        ///        "eventDescription": "Annual Music Festival featuring live bands, food trucks, and activities. Location: Central Park. Duration: 3 days."
        ///     }
        ///
        /// Sample response:
        ///
        ///     {
        ///        "message": "Event knowledge ingested successfully",
        ///        "eventId": "507f1f77bcf86cd799439011"
        ///     }
        ///
        /// </remarks>
        [HttpPost("ai-ingest/{eventId}")]
        [ProducesResponseType(typeof(object), 200)]
        [ProducesResponseType(typeof(string), 400)]
        [ProducesResponseType(401)]
        [ProducesResponseType(503)]
        public async Task<ActionResult> IngestEventKnowledge(string eventId, [FromBody] IngestKnowledgeRequestDto request)
        {
            try
            {
                if (string.IsNullOrEmpty(request.EventDescription))
                {
                    return BadRequest("Event description is required");
                }

                Console.WriteLine($"[AI Ingest] Ingesting knowledge for event: {eventId}");

                var result = await _aiService.IngestEventKnowledgeAsync(eventId, request.EventDescription);

                if (result)
                {
                    Console.WriteLine($"[AI Ingest] Successfully ingested knowledge for event: {eventId}");
                    return Ok(new { message = "Event knowledge ingested successfully", eventId });
                }
                else
                {
                    return BadRequest("Failed to ingest event knowledge");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[AI Ingest] Error: {ex.Message}");
                return BadRequest($"Error ingesting event knowledge: {ex.Message}");
            }
        }
    }
} 