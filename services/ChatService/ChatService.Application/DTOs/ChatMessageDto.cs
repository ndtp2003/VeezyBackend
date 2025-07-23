using System.ComponentModel.DataAnnotations;
using ChatService.Domain.Entities;

namespace ChatService.Application.DTOs
{
    public class CreateMessageDto
    {
        [Required]
        public string RoomId { get; set; } = string.Empty;
        
        // SenderUserId will be set by the controller from JWT token, not required from client
        public string SenderUserId { get; set; } = string.Empty;
        
        [Required]
        public string Content { get; set; } = string.Empty;
        
        public int Type { get; set; } = 0;
        
        public List<string> MentionedUserIds { get; set; } = new List<string>();
        public List<MessageAttachmentDto> Attachments { get; set; } = new List<MessageAttachmentDto>();
        
        public string? ReplyToMessageId { get; set; }
    }

    public class UpdateMessageDto
    {
        [Required]
        public string Content { get; set; } = string.Empty;
    }

    public class ChatMessageDto
    {
        public string Id { get; set; } = string.Empty;
        public string RoomId { get; set; } = string.Empty;
        public string SenderUserId { get; set; } = string.Empty;
        public string SenderUserName { get; set; } = string.Empty;
        public string? SenderAvatarUrl { get; set; }
        public string Content { get; set; } = string.Empty;
        public MessageType Type { get; set; }
        public List<MessageAttachmentDto> Attachments { get; set; } = new List<MessageAttachmentDto>();
        public string? ReplyToMessageId { get; set; }
        public ChatMessageDto? ReplyToMessage { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
        public bool IsEdited { get; set; }
        public bool IsDeleted { get; set; }
        public List<string> ReadByUserIds { get; set; } = new List<string>();
        public List<string> MentionedUserIds { get; set; } = new List<string>(); // userId được tag
    }

    public class MessageAttachmentDto
    {
        public string Id { get; set; } = string.Empty;
        public string FileName { get; set; } = string.Empty;
        public string FileUrl { get; set; } = string.Empty;
        public string FileType { get; set; } = string.Empty;
        public long FileSize { get; set; }
    }

    public class PaginationDto
    {
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 20;
    }

    public class PaginatedResponseDto<T>
    {
        public List<T> Items { get; set; } = new List<T>();
        public int TotalItems { get; set; }
        public int TotalPages { get; set; }
        public int CurrentPage { get; set; }
        public bool HasNextPage { get; set; }
        public bool HasPreviousPage { get; set; }
    }


} 