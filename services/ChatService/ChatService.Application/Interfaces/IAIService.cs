using ChatService.Application.DTOs;

namespace ChatService.Application.Interfaces
{
    /// <summary>
    /// Interface cho AI service - xử lý RAG-based chatbot
    /// </summary>
    public interface IAIService
    {
        /// <summary>
        /// Xử lý câu hỏi từ user với AI chatbot
        /// </summary>
        /// <param name="question">Câu hỏi từ user</param>
        /// <param name="eventId">ID của event (optional) để context cụ thể</param>
        /// <returns>Phản hồi từ AI với câu trả lời và sources</returns>
        Task<AIChatResponseDto?> ProcessChatRequestAsync(string question, string? eventId = null);

        /// <summary>
        /// Ingest knowledge về event vào vector database
        /// </summary>
        /// <param name="eventId">ID của event</param>
        /// <param name="eventDescription">Mô tả chi tiết của event</param>
        /// <returns>True nếu thành công</returns>
        Task<bool> IngestEventKnowledgeAsync(string eventId, string eventDescription);
    }
}
