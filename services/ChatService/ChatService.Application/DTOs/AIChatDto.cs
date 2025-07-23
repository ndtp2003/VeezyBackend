using System.ComponentModel.DataAnnotations;

namespace ChatService.Application.DTOs
{
    /// <summary>
    /// Request DTO for AI chat functionality
    /// </summary>
    public class AIChatRequestDto
    {
        /// <summary>
        /// User's question or message to the AI chatbot
        /// </summary>
        /// <example>What time does the music festival start?</example>
        [Required(ErrorMessage = "Question is required")]
        public string Question { get; set; } = string.Empty;
        
        /// <summary>
        /// Optional event ID to provide context for the AI response
        /// </summary>
        /// <example>507f1f77bcf86cd799439011</example>
        public string? EventId { get; set; }
        
        /// <summary>
        /// Optional chat room ID to send AI response to the room
        /// </summary>
        /// <example>room_12345</example>
        public string? RoomId { get; set; }
    }

    /// <summary>
    /// Response DTO containing AI-generated answer and sources
    /// </summary>
    public class AIChatResponseDto
    {
        /// <summary>
        /// AI-generated answer to user's question
        /// </summary>
        /// <example>The music festival starts at 7:00 PM on Saturday.</example>
        public string Answer { get; set; } = string.Empty;
        
        /// <summary>
        /// List of source documents or references used to generate the answer
        /// </summary>
        /// <example>["Event Description", "FAQ Document"]</example>
        public List<string> Sources { get; set; } = new();
    }

    /// <summary>
    /// Request DTO for ingesting event knowledge into AI system
    /// </summary>
    public class IngestKnowledgeRequestDto
    {
        /// <summary>
        /// Detailed description of the event for knowledge base ingestion
        /// </summary>
        /// <example>Annual Music Festival featuring live bands, food trucks, and activities for all ages. Location: Central Park. Duration: 3 days.</example>
        [Required(ErrorMessage = "Event description is required")]
        public string EventDescription { get; set; } = string.Empty;
    }
}
