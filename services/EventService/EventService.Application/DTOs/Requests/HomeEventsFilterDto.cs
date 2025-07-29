namespace EventService.Application.DTOs.Requests
{
    public class HomeEventsFilterDto
    {
        // Search filter - tìm kiếm theo tên, mô tả, địa điểm
        public string? SearchTerm { get; set; }
        
        // Creator filter - tìm kiếm theo tên người tạo sự kiện
        public string? CreatedByFullName { get; set; }
        
        // Category filter - lọc theo category (có thể chọn nhiều)
        public List<string>? CategoryIds { get; set; }
        
        // Location filter - lọc theo địa điểm
        public string? Location { get; set; }
        
        // Time filter - chỉ lấy sự kiện sắp diễn ra
        public bool OnlyUpcoming { get; set; } = false;
        
        // Sort options - sắp xếp theo thời gian hoặc tên
        public string? SortBy { get; set; } = "StartAt"; // StartAt, EventName
        public bool SortDescending { get; set; } = false;
    }
} 