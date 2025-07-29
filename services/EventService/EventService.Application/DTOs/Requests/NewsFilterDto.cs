namespace EventService.Application.DTOs.Requests
{
    public class NewsFilterDto
    {
        // Search filter - tìm kiếm theo tiêu đề, mô tả, nội dung
        public string? SearchTerm { get; set; }
        
        // Author filter - tìm kiếm theo tên người tạo tin tức
        public string? AuthorFullName { get; set; }
        
        // Event filter - lọc theo event ID
        public string? EventId { get; set; }
        
        // Author filter - lọc theo author ID (userId)
        public string? AuthorId { get; set; }
        
        // Sort options
        public string? SortBy { get; set; } = "CreatedAt"; // CreatedAt, UpdatedAt, NewsTitle
        public bool SortDescending { get; set; } = true; // Mặc định sắp xếp mới nhất trước
    }
} 