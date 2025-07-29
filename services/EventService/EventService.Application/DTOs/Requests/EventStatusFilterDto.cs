namespace EventService.Application.DTOs.Requests
{
    public class EventStatusFilterDto
    {
        // Search filter - tìm kiếm theo tên, mô tả, địa điểm
        public string? SearchTerm { get; set; }
        
        // Creator filter - tìm kiếm theo tên người tạo sự kiện
        public string? CreatedByFullName { get; set; }
        
        // Category filter - lọc theo danh sách category IDs
        public List<string>? CategoryIds { get; set; }
        
        // Location filter - lọc theo địa điểm
        public string? Location { get; set; }
        
        // Date range filters
        public DateTime? StartFrom { get; set; }
        public DateTime? StartTo { get; set; }
        public DateTime? EndFrom { get; set; }
        public DateTime? EndTo { get; set; }
        
        // Creator filter - lọc theo người tạo (userId)
        public string? CreatedBy { get; set; }
        
        // Sort options
        public string? SortBy { get; set; } = "CreatedAt"; // CreatedAt, StartAt, EventName, SoldTicketsCount
        public bool SortDescending { get; set; } = true; // Mặc định sắp xếp mới nhất trước
    }
} 