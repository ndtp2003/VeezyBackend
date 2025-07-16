using SharedPref.Enums;

namespace AnalyticsService.Infrastructure.Services
{
    public static class LocalizationService
    {
        private static readonly Dictionary<string, Dictionary<Language, string>> _translations = new()
        {
            // Header translations
            ["export_title"] = new()
            {
                [Language.Eng] = "VEEZY ANALYTICS EXPORT",
                [Language.Vie] = "BÁO CÁO PHÂN TÍCH VEEZY",
                [Language.Default] = "VEEZY ANALYTICS EXPORT"
            },
            ["report_type"] = new()
            {
                [Language.Eng] = "Report Type",
                [Language.Vie] = "Loại Báo Cáo", 
                [Language.Default] = "Report Type"
            },
            ["generated_at"] = new()
            {
                [Language.Eng] = "Generated At",
                [Language.Vie] = "Tạo Lúc",
                [Language.Default] = "Generated At"
            },
            ["data_export"] = new()
            {
                [Language.Eng] = "Data Export",
                [Language.Vie] = "Xuất Dữ Liệu",
                [Language.Default] = "Data Export"
            },
            
            // Revenue Analytics
            ["revenue_analytics"] = new()
            {
                [Language.Eng] = "=== REVENUE ANALYTICS ===",
                [Language.Vie] = "=== PHÂN TÍCH DOANH THU ===",
                [Language.Default] = "=== REVENUE ANALYTICS ==="
            },
            ["metric"] = new()
            {
                [Language.Eng] = "Metric",
                [Language.Vie] = "Chỉ Số",
                [Language.Default] = "Metric"
            },
            ["value"] = new()
            {
                [Language.Eng] = "Value", 
                [Language.Vie] = "Giá Trị",
                [Language.Default] = "Value"
            },
            ["currency"] = new()
            {
                [Language.Eng] = "Currency",
                [Language.Vie] = "Tiền Tệ", 
                [Language.Default] = "Currency"
            },
            ["total_revenue"] = new()
            {
                [Language.Eng] = "Total Revenue",
                [Language.Vie] = "Tổng Doanh Thu",
                [Language.Default] = "Total Revenue"
            },
            ["this_month"] = new()
            {
                [Language.Eng] = "This Month",
                [Language.Vie] = "Tháng Này",
                [Language.Default] = "This Month"
            },
            ["last_month"] = new()
            {
                [Language.Eng] = "Last Month", 
                [Language.Vie] = "Tháng Trước",
                [Language.Default] = "Last Month"
            },
            ["growth"] = new()
            {
                [Language.Eng] = "Growth",
                [Language.Vie] = "Tăng Trưởng",
                [Language.Default] = "Growth"
            },
            
            // Ticket Analytics
            ["ticket_analytics"] = new()
            {
                [Language.Eng] = "=== TICKET ANALYTICS ===",
                [Language.Vie] = "=== PHÂN TÍCH VÉ ===",
                [Language.Default] = "=== TICKET ANALYTICS ==="
            },
            ["count"] = new()
            {
                [Language.Eng] = "Count",
                [Language.Vie] = "Số Lượng",
                [Language.Default] = "Count"
            },
            ["percentage"] = new()
            {
                [Language.Eng] = "Percentage",
                [Language.Vie] = "Phần Trăm",
                [Language.Default] = "Percentage"
            },
            ["total_tickets"] = new()
            {
                [Language.Eng] = "Total Tickets",
                [Language.Vie] = "Tổng Số Vé",
                [Language.Default] = "Total Tickets"
            },
            ["sold_tickets"] = new()
            {
                [Language.Eng] = "Sold Tickets",
                [Language.Vie] = "Vé Đã Bán",
                [Language.Default] = "Sold Tickets"
            },
            ["available_tickets"] = new()
            {
                [Language.Eng] = "Available Tickets", 
                [Language.Vie] = "Vé Còn Lại",
                [Language.Default] = "Available Tickets"
            },
            ["conversion_rate"] = new()
            {
                [Language.Eng] = "Conversion Rate",
                [Language.Vie] = "Tỷ Lệ Chuyển Đổi",
                [Language.Default] = "Conversion Rate"
            },
            
            // Dashboard Overview
            ["dashboard_overview"] = new()
            {
                [Language.Eng] = "=== DASHBOARD OVERVIEW ===",
                [Language.Vie] = "=== TỔNG QUAN BẢNG ĐIỀU KHIỂN ===", 
                [Language.Default] = "=== DASHBOARD OVERVIEW ==="
            },
            ["kpi"] = new()
            {
                [Language.Eng] = "KPI",
                [Language.Vie] = "Chỉ Số KPI",
                [Language.Default] = "KPI"
            },
            ["current_value"] = new()
            {
                [Language.Eng] = "Current Value",
                [Language.Vie] = "Giá Trị Hiện Tại",
                [Language.Default] = "Current Value"
            },
            ["previous_value"] = new()
            {
                [Language.Eng] = "Previous Value",
                [Language.Vie] = "Giá Trị Trước",
                [Language.Default] = "Previous Value"
            },
            ["change"] = new()
            {
                [Language.Eng] = "Change",
                [Language.Vie] = "Thay Đổi",
                [Language.Default] = "Change"
            },
            ["total_events"] = new()
            {
                [Language.Eng] = "Total Events",
                [Language.Vie] = "Tổng Sự Kiện",
                [Language.Default] = "Total Events"
            },
            ["total_users"] = new()
            {
                [Language.Eng] = "Total Users",
                [Language.Vie] = "Tổng Người Dùng", 
                [Language.Default] = "Total Users"
            },
            ["active_events"] = new()
            {
                [Language.Eng] = "Active Events",
                [Language.Vie] = "Sự Kiện Đang Hoạt Động",
                [Language.Default] = "Active Events"
            },
            
            // Raw Data
            ["raw_data"] = new()
            {
                [Language.Eng] = "=== RAW DATA ===",
                [Language.Vie] = "=== DỮ LIỆU THÔ ===",
                [Language.Default] = "=== RAW DATA ==="
            },
            ["field"] = new()
            {
                [Language.Eng] = "Field",
                [Language.Vie] = "Trường",
                [Language.Default] = "Field"
            },
            ["data"] = new()
            {
                [Language.Eng] = "Data",
                [Language.Vie] = "Dữ Liệu",
                [Language.Default] = "Data"
            },
            
            // Data Export
            ["data_export_section"] = new()
            {
                [Language.Eng] = "=== DATA EXPORT ===",
                [Language.Vie] = "=== XUẤT DỮ LIỆU ===",
                [Language.Default] = "=== DATA EXPORT ==="
            },
            ["status"] = new()
            {
                [Language.Eng] = "Status",
                [Language.Vie] = "Trạng Thái",
                [Language.Default] = "Status"
            },
            ["mock_data_generated"] = new()
            {
                [Language.Eng] = "Mock Data Generated",
                [Language.Vie] = "Dữ Liệu Mẫu Được Tạo",
                [Language.Default] = "Mock Data Generated"
            },
            ["note"] = new()
            {
                [Language.Eng] = "Note",
                [Language.Vie] = "Ghi Chú",
                [Language.Default] = "Note"
            },
            ["replace_with_actual"] = new()
            {
                [Language.Eng] = "Replace with actual data processing",
                [Language.Vie] = "Thay thế bằng xử lý dữ liệu thực tế",
                [Language.Default] = "Replace with actual data processing"
            },
            
            // Implementation Note
            ["implementation_note"] = new()
            {
                [Language.Eng] = "=== IMPLEMENTATION NOTE ===",
                [Language.Vie] = "=== GHI CHÚ THỰC HIỆN ===",
                [Language.Default] = "=== IMPLEMENTATION NOTE ==="
            },
            ["info"] = new()
            {
                [Language.Eng] = "Info",
                [Language.Vie] = "Thông Tin",
                [Language.Default] = "Info"
            },
            ["sample_data_testing"] = new()
            {
                [Language.Eng] = "This is sample data for testing",
                [Language.Vie] = "Đây là dữ liệu mẫu để kiểm tra",
                [Language.Default] = "This is sample data for testing"
            },
            ["todo"] = new()
            {
                [Language.Eng] = "TODO",
                [Language.Vie] = "CẦN LÀM",
                [Language.Default] = "TODO"
            },
            ["implement_actual_logic"] = new()
            {
                [Language.Eng] = "Implement actual data processing logic",
                [Language.Vie] = "Thực hiện logic xử lý dữ liệu thực tế",
                [Language.Default] = "Implement actual data processing logic"
            },
            ["libraries"] = new()
            {
                [Language.Eng] = "Libraries",
                [Language.Vie] = "Thư Viện",
                [Language.Default] = "Libraries"
            },
            ["consider_excel_libs"] = new()
            {
                [Language.Eng] = "Consider EPPlus or ClosedXML for advanced Excel features",
                [Language.Vie] = "Cân nhắc EPPlus hoặc ClosedXML cho tính năng Excel nâng cao",
                [Language.Default] = "Consider EPPlus or ClosedXML for advanced Excel features"
            },
            
            // User Analytics
            ["users"] = new()
            {
                [Language.Eng] = "users",
                [Language.Vie] = "người dùng",
                [Language.Default] = "users"
            },
            ["events"] = new()
            {
                [Language.Eng] = "events", 
                [Language.Vie] = "sự kiện",
                [Language.Default] = "events"
            },
            ["financial"] = new()
            {
                [Language.Eng] = "financial",
                [Language.Vie] = "tài chính",
                [Language.Default] = "financial"
            },
            ["revenue"] = new()
            {
                [Language.Eng] = "revenue",
                [Language.Vie] = "doanh thu",
                [Language.Default] = "revenue"
            },
            ["tickets"] = new()
            {
                [Language.Eng] = "tickets",
                [Language.Vie] = "vé",
                [Language.Default] = "tickets"
            },
            ["dashboard"] = new()
            {
                [Language.Eng] = "dashboard",
                [Language.Vie] = "bảng điều khiển",
                [Language.Default] = "dashboard"
            },
            
            // Error handling
            ["error_processing_data"] = new()
            {
                [Language.Eng] = "Error processing data",
                [Language.Vie] = "Lỗi xử lý dữ liệu",
                [Language.Default] = "Error processing data"
            },
            ["no_data_provided"] = new()
            {
                [Language.Eng] = "No data provided",
                [Language.Vie] = "Không có dữ liệu",
                [Language.Default] = "No data provided"
            },
            ["error"] = new()
            {
                [Language.Eng] = "Error",
                [Language.Vie] = "Lỗi",
                [Language.Default] = "Error"
            },
            
            // Dashboard Types
            ["admin_dashboard"] = new()
            {
                [Language.Eng] = "=== ADMIN DASHBOARD ===",
                [Language.Vie] = "=== BẢNG ĐIỀU KHIỂN ADMIN ===",
                [Language.Default] = "=== ADMIN DASHBOARD ==="
            },
            ["event_manager_dashboard"] = new()
            {
                [Language.Eng] = "=== EVENT MANAGER DASHBOARD ===",
                [Language.Vie] = "=== BẢNG ĐIỀU KHIỂN QUẢN LÝ SỰ KIỆN ===",
                [Language.Default] = "=== EVENT MANAGER DASHBOARD ==="
            },
            
            // Revenue Periods
            ["today_revenue"] = new()
            {
                [Language.Eng] = "Today Revenue",
                [Language.Vie] = "Doanh Thu Hôm Nay",
                [Language.Default] = "Today Revenue"
            },
            ["week_revenue"] = new()
            {
                [Language.Eng] = "Week Revenue",
                [Language.Vie] = "Doanh Thu Tuần",
                [Language.Default] = "Week Revenue"
            },
            ["month_revenue"] = new()
            {
                [Language.Eng] = "Month Revenue",
                [Language.Vie] = "Doanh Thu Tháng",
                [Language.Default] = "Month Revenue"
            },
            ["year_revenue"] = new()
            {
                [Language.Eng] = "Year Revenue",
                [Language.Vie] = "Doanh Thu Năm",
                [Language.Default] = "Year Revenue"
            },
            
            // Timeline and Events
            ["revenue_timeline"] = new()
            {
                [Language.Eng] = "=== REVENUE TIMELINE ===",
                [Language.Vie] = "=== DÒNG THỜI GIAN DOANH THU ===",
                [Language.Default] = "=== REVENUE TIMELINE ==="
            },
            ["period"] = new()
            {
                [Language.Eng] = "Period",
                [Language.Vie] = "Thời Kỳ",
                [Language.Default] = "Period"
            },
            ["top_events"] = new()
            {
                [Language.Eng] = "=== TOP EVENTS ===",
                [Language.Vie] = "=== SỰ KIỆN HÀNG ĐẦU ===",
                [Language.Default] = "=== TOP EVENTS ==="
            },
            ["event_name"] = new()
            {
                [Language.Eng] = "Event Name",
                [Language.Vie] = "Tên Sự Kiện",
                [Language.Default] = "Event Name"
            },
            ["tickets_sold"] = new()
            {
                [Language.Eng] = "Tickets Sold",
                [Language.Vie] = "Vé Đã Bán",
                [Language.Default] = "Tickets Sold"
            },
            ["start_date"] = new()
            {
                [Language.Eng] = "Start Date",
                [Language.Vie] = "Ngày Bắt Đầu",
                [Language.Default] = "Start Date"
            },
            ["days_until"] = new()
            {
                [Language.Eng] = "Days Until",
                [Language.Vie] = "Số Ngày Còn Lại",
                [Language.Default] = "Days Until"
            },
            ["upcoming_events"] = new()
            {
                [Language.Eng] = "=== UPCOMING EVENTS ===",
                [Language.Vie] = "=== SỰ KIỆN SẮP DIỄN RA ===",
                [Language.Default] = "=== UPCOMING EVENTS ==="
            },
            
            // Analytics Types
            ["user_analytics"] = new()
            {
                [Language.Eng] = "=== USER ANALYTICS ===",
                [Language.Vie] = "=== PHÂN TÍCH NGƯỜI DÙNG ===",
                [Language.Default] = "=== USER ANALYTICS ==="
            },
            ["event_analytics"] = new()
            {
                [Language.Eng] = "=== EVENT ANALYTICS ===",
                [Language.Vie] = "=== PHÂN TÍCH SỰ KIỆN ===",
                [Language.Default] = "=== EVENT ANALYTICS ==="
            },
            ["financial_analytics"] = new()
            {
                [Language.Eng] = "=== FINANCIAL ANALYTICS ===",
                [Language.Vie] = "=== PHÂN TÍCH TÀI CHÍNH ===",
                [Language.Default] = "=== FINANCIAL ANALYTICS ==="
            },
            
            // User Growth
            ["new_users_today"] = new()
            {
                [Language.Eng] = "New Users Today",
                [Language.Vie] = "Người Dùng Mới Hôm Nay",
                [Language.Default] = "New Users Today"
            },
            ["new_users_this_week"] = new()
            {
                [Language.Eng] = "New Users This Week",
                [Language.Vie] = "Người Dùng Mới Tuần Này",
                [Language.Default] = "New Users This Week"
            },
            ["new_users_this_month"] = new()
            {
                [Language.Eng] = "New Users This Month",
                [Language.Vie] = "Người Dùng Mới Tháng Này",
                [Language.Default] = "New Users This Month"
            },
            ["new_users_this_year"] = new()
            {
                [Language.Eng] = "New Users This Year",
                [Language.Vie] = "Người Dùng Mới Năm Này",
                [Language.Default] = "New Users This Year"
            },
            ["active_users"] = new()
            {
                [Language.Eng] = "Active Users",
                [Language.Vie] = "Người Dùng Hoạt Động",
                [Language.Default] = "Active Users"
            },
            ["inactive_users"] = new()
            {
                [Language.Eng] = "Inactive Users",
                [Language.Vie] = "Người Dùng Không Hoạt Động",
                [Language.Default] = "Inactive Users"
            },
            
            // Demographics
            ["users_by_gender"] = new()
            {
                [Language.Eng] = "=== USERS BY GENDER ===",
                [Language.Vie] = "=== NGƯỜI DÙNG THEO GIỚI TÍNH ===",
                [Language.Default] = "=== USERS BY GENDER ==="
            },
            ["gender"] = new()
            {
                [Language.Eng] = "Gender",
                [Language.Vie] = "Giới Tính",
                [Language.Default] = "Gender"
            },
            ["users_by_age"] = new()
            {
                [Language.Eng] = "=== USERS BY AGE ===",
                [Language.Vie] = "=== NGƯỜI DÙNG THEO TUỔI ===",
                [Language.Default] = "=== USERS BY AGE ==="
            },
            ["age_group"] = new()
            {
                [Language.Eng] = "Age Group",
                [Language.Vie] = "Nhóm Tuổi",
                [Language.Default] = "Age Group"
            },
            
            // Event Status
            ["ongoing_events"] = new()
            {
                [Language.Eng] = "Ongoing Events",
                [Language.Vie] = "Sự Kiện Đang Diễn Ra",
                [Language.Default] = "Ongoing Events"
            },
            ["completed_events"] = new()
            {
                [Language.Eng] = "Completed Events",
                [Language.Vie] = "Sự Kiện Đã Hoàn Thành",
                [Language.Default] = "Completed Events"
            },
            ["events_by_status"] = new()
            {
                [Language.Eng] = "=== EVENTS BY STATUS ===",
                [Language.Vie] = "=== SỰ KIỆN THEO TRẠNG THÁI ===",
                [Language.Default] = "=== EVENTS BY STATUS ==="
            },
            ["top_performing_events"] = new()
            {
                [Language.Eng] = "=== TOP PERFORMING EVENTS ===",
                [Language.Vie] = "=== SỰ KIỆN HIỆU SUẤT TỐT NHẤT ===",
                [Language.Default] = "=== TOP PERFORMING EVENTS ==="
            },
            
            // Financial
            ["total_withdrawals"] = new()
            {
                [Language.Eng] = "Total Withdrawals",
                [Language.Vie] = "Tổng Rút Tiền",
                [Language.Default] = "Total Withdrawals"
            },
            ["pending_withdrawals"] = new()
            {
                [Language.Eng] = "Pending Withdrawals",
                [Language.Vie] = "Rút Tiền Đang Chờ",
                [Language.Default] = "Pending Withdrawals"
            },
            ["platform_fees"] = new()
            {
                [Language.Eng] = "Platform Fees",
                [Language.Vie] = "Phí Nền Tảng",
                [Language.Default] = "Platform Fees"
            },
            ["platform_revenue"] = new()
            {
                [Language.Eng] = "Platform Revenue",
                [Language.Vie] = "Doanh Thu Nền Tảng",
                [Language.Default] = "Platform Revenue"
            },
            
            // Activities
            ["activity"] = new()
            {
                [Language.Eng] = "Activity",
                [Language.Vie] = "Hoạt Động",
                [Language.Default] = "Activity"
            },
            ["description"] = new()
            {
                [Language.Eng] = "Description",
                [Language.Vie] = "Mô Tả",
                [Language.Default] = "Description"
            },
            ["timestamp"] = new()
            {
                [Language.Eng] = "Timestamp",
                [Language.Vie] = "Thời Gian",
                [Language.Default] = "Timestamp"
            },
            ["recent_activities"] = new()
            {
                [Language.Eng] = "=== RECENT ACTIVITIES ===",
                [Language.Vie] = "=== HOẠT ĐỘNG GẦN ĐÂY ===",
                [Language.Default] = "=== RECENT ACTIVITIES ==="
            },
            
            // Tickets
            ["total_tickets_created"] = new()
            {
                [Language.Eng] = "Total Tickets Created",
                [Language.Vie] = "Tổng Vé Đã Tạo",
                [Language.Default] = "Total Tickets Created"
            },
            ["total_tickets_sold"] = new()
            {
                [Language.Eng] = "Total Tickets Sold",
                [Language.Vie] = "Tổng Vé Đã Bán",
                [Language.Default] = "Total Tickets Sold"
            },
            ["ticket_sales_percentage"] = new()
            {
                [Language.Eng] = "Ticket Sales Percentage",
                [Language.Vie] = "Tỷ Lệ Bán Vé",
                [Language.Default] = "Ticket Sales Percentage"
            },
            
            // Additional Financial Terms
            ["net_revenue"] = new()
            {
                [Language.Eng] = "Net Revenue",
                [Language.Vie] = "Doanh Thu Ròng",
                [Language.Default] = "Net Revenue"
            },
            ["average_ticket_price"] = new()
            {
                [Language.Eng] = "Average Ticket Price",
                [Language.Vie] = "Giá Vé Trung Bình",
                [Language.Default] = "Average Ticket Price"
            },
            ["sales_trend"] = new()
            {
                [Language.Eng] = "=== SALES TREND ===",
                [Language.Vie] = "=== XU HƯỚNG BÁN VÉ ===",
                [Language.Default] = "=== SALES TREND ==="
            },
            ["event_manager"] = new()
            {
                [Language.Eng] = "Event Manager",
                [Language.Vie] = "Quản Lý Sự Kiện",
                [Language.Default] = "Event Manager"
            },
            ["available_balance"] = new()
            {
                [Language.Eng] = "Available Balance",
                [Language.Vie] = "Số Dư Khả Dụng",
                [Language.Default] = "Available Balance"
            },

            // News analytics
            ["news_analytics"] = new()
            {
                [Language.Eng] = "=== NEWS ANALYTICS ===",
                [Language.Vie] = "=== PHÂN TÍCH TIN TỨC ===",
                [Language.Default] = "=== NEWS ANALYTICS ==="
            },
            ["total_news"] = new()
            {
                [Language.Eng] = "Total News",
                [Language.Vie] = "Tổng Số Tin Tức",
                [Language.Default] = "Total News"
            },
            ["news_today"] = new()
            {
                [Language.Eng] = "News Today",
                [Language.Vie] = "Tin Tức Hôm Nay",
                [Language.Default] = "News Today"
            },
            ["news_this_week"] = new()
            {
                [Language.Eng] = "News This Week",
                [Language.Vie] = "Tin Tức Tuần Này",
                [Language.Default] = "News This Week"
            },
            ["news_this_month"] = new()
            {
                [Language.Eng] = "News This Month",
                [Language.Vie] = "Tin Tức Tháng Này",
                [Language.Default] = "News This Month"
            },
            ["news_this_year"] = new()
            {
                [Language.Eng] = "News This Year",
                [Language.Vie] = "Tin Tức Năm Này",
                [Language.Default] = "News This Year"
            },
            ["pending_news"] = new()
            {
                [Language.Eng] = "Pending News",
                [Language.Vie] = "Tin Tức Chờ Duyệt",
                [Language.Default] = "Pending News"
            },
            ["approved_news"] = new()
            {
                [Language.Eng] = "Approved News",
                [Language.Vie] = "Tin Tức Đã Duyệt",
                [Language.Default] = "Approved News"
            },
            ["rejected_news"] = new()
            {
                [Language.Eng] = "Rejected News",
                [Language.Vie] = "Tin Tức Bị Từ Chối",
                [Language.Default] = "Rejected News"
            },
            ["visible_news"] = new()
            {
                [Language.Eng] = "Visible News",
                [Language.Vie] = "Tin Tức Hiển Thị",
                [Language.Default] = "Visible News"
            },
            ["hidden_news"] = new()
            {
                [Language.Eng] = "Hidden News",
                [Language.Vie] = "Tin Tức Ẩn",
                [Language.Default] = "Hidden News"
            },
            ["news_by_status"] = new()
            {
                [Language.Eng] = "=== NEWS BY STATUS ===",
                [Language.Vie] = "=== TIN TỨC THEO TRẠNG THÁI ===",
                [Language.Default] = "=== NEWS BY STATUS ==="
            },
            ["news_by_event"] = new()
            {
                [Language.Eng] = "=== NEWS BY EVENT ===",
                [Language.Vie] = "=== TIN TỨC THEO SỰ KIỆN ===",
                [Language.Default] = "=== NEWS BY EVENT ==="
            },
            ["news_by_author"] = new()
            {
                [Language.Eng] = "=== NEWS BY AUTHOR ===",
                [Language.Vie] = "=== TIN TỨC THEO TÁC GIẢ ===",
                [Language.Default] = "=== NEWS BY AUTHOR ==="
            },
            ["recent_news"] = new()
            {
                [Language.Eng] = "=== RECENT NEWS ===",
                [Language.Vie] = "=== TIN TỨC GẦN ĐÂY ===",
                [Language.Default] = "=== RECENT NEWS ==="
            },
            ["news_title"] = new()
            {
                [Language.Eng] = "News Title",
                [Language.Vie] = "Tiêu Đề Tin Tức",
                [Language.Default] = "News Title"
            },
            ["author_name"] = new()
            {
                [Language.Eng] = "Author Name",
                [Language.Vie] = "Tên Tác Giả",
                [Language.Default] = "Author Name"
            },
            ["news_count"] = new()
            {
                [Language.Eng] = "News Count",
                [Language.Vie] = "Số Lượng Tin Tức",
                [Language.Default] = "News Count"
            },
            ["approved_count"] = new()
            {
                [Language.Eng] = "Approved Count",
                [Language.Vie] = "Số Lượng Đã Duyệt",
                [Language.Default] = "Approved Count"
            },
            ["pending_count"] = new()
            {
                [Language.Eng] = "Pending Count",
                [Language.Vie] = "Số Lượng Chờ Duyệt",
                [Language.Default] = "Pending Count"
            },
            ["approval_rate"] = new()
            {
                [Language.Eng] = "Approval Rate",
                [Language.Vie] = "Tỷ Lệ Duyệt",
                [Language.Default] = "Approval Rate"
            },
            ["news_approval_metrics"] = new()
            {
                [Language.Eng] = "=== NEWS APPROVAL METRICS ===",
                [Language.Vie] = "=== CHỈ SỐ DUYỆT TIN TỨC ===",
                [Language.Default] = "=== NEWS APPROVAL METRICS ==="
            },
            ["pending_approvals"] = new()
            {
                [Language.Eng] = "Pending Approvals",
                [Language.Vie] = "Chờ Duyệt",
                [Language.Default] = "Pending Approvals"
            },
            ["approved_today"] = new()
            {
                [Language.Eng] = "Approved Today",
                [Language.Vie] = "Duyệt Hôm Nay",
                [Language.Default] = "Approved Today"
            },
            ["rejected_today"] = new()
            {
                [Language.Eng] = "Rejected Today",
                [Language.Vie] = "Từ Chối Hôm Nay",
                [Language.Default] = "Rejected Today"
            },
            ["approved_this_week"] = new()
            {
                [Language.Eng] = "Approved This Week",
                [Language.Vie] = "Duyệt Tuần Này",
                [Language.Default] = "Approved This Week"
            },
            ["rejected_this_week"] = new()
            {
                [Language.Eng] = "Rejected This Week",
                [Language.Vie] = "Từ Chối Tuần Này",
                [Language.Default] = "Rejected This Week"
            },
            ["news_growth_trend"] = new()
            {
                [Language.Eng] = "=== NEWS GROWTH TREND ===",
                [Language.Vie] = "=== XU HƯỚNG TĂNG TRƯỞNG TIN TỨC ===",
                [Language.Default] = "=== NEWS GROWTH TREND ==="
            },
            ["new_news"] = new()
            {
                [Language.Eng] = "New News",
                [Language.Vie] = "Tin Tức Mới",
                [Language.Default] = "New News"
            },

            // Data export terms
            ["data_export_section"] = new()
            {
                [Language.Eng] = "=== DATA EXPORT ===",
                [Language.Vie] = "=== XUẤT DỮ LIỆU ===",
                [Language.Default] = "=== DATA EXPORT ==="
            },
            ["status"] = new()
            {
                [Language.Eng] = "Status",
                [Language.Vie] = "Trạng Thái",
                [Language.Default] = "Status"
            },
            ["mock_data_generated"] = new()
            {
                [Language.Eng] = "Mock Data Generated",
                [Language.Vie] = "Dữ Liệu Mẫu Được Tạo",
                [Language.Default] = "Mock Data Generated"
            },
            ["note"] = new()
            {
                [Language.Eng] = "Note",
                [Language.Vie] = "Ghi Chú",
                [Language.Default] = "Note"
            },
            ["replace_with_actual"] = new()
            {
                [Language.Eng] = "Replace with actual data processing",
                [Language.Vie] = "Thay thế bằng xử lý dữ liệu thực tế",
                [Language.Default] = "Replace with actual data processing"
            },
            
            // EventManager Export Specific
            ["event_manager_analytics_report"] = new()
            {
                [Language.Eng] = "EVENT MANAGER ANALYTICS REPORT",
                [Language.Vie] = "BÁO CÁO PHÂN TÍCH CHO QUẢN LÝ SỰ KIỆN",
                [Language.Default] = "EVENT MANAGER ANALYTICS REPORT"
            },
            ["event_manager_id"] = new()
            {
                [Language.Eng] = "Event Manager ID",
                [Language.Vie] = "ID Quản lý sự kiện",
                [Language.Default] = "Event Manager ID"
            },
            ["total_events_managed"] = new()
            {
                [Language.Eng] = "Total Events Managed",
                [Language.Vie] = "Tổng số sự kiện quản lý",
                [Language.Default] = "Total Events Managed"
            },
            ["export_date"] = new()
            {
                [Language.Eng] = "Export Date",
                [Language.Vie] = "Ngày xuất",
                [Language.Default] = "Export Date"
            },
            ["events_summary"] = new()
            {
                [Language.Eng] = "EVENTS SUMMARY",
                [Language.Vie] = "TÓM TẮT SỰ KIỆN",
                [Language.Default] = "EVENTS SUMMARY"
            },
            ["event_type"] = new()
            {
                [Language.Eng] = "Event Type",
                [Language.Vie] = "Loại sự kiện",
                [Language.Default] = "Event Type"
            },
            ["analytics_data"] = new()
            {
                [Language.Eng] = "ANALYTICS DATA",
                [Language.Vie] = "DỮ LIỆU PHÂN TÍCH",
                [Language.Default] = "ANALYTICS DATA"
            },
            ["revenue_by_event"] = new()
            {
                [Language.Eng] = "Revenue by Event",
                [Language.Vie] = "Doanh thu theo sự kiện",
                [Language.Default] = "Revenue by Event"
            },
            ["gross_revenue"] = new()
            {
                [Language.Eng] = "Gross Revenue",
                [Language.Vie] = "Doanh thu gộp",
                [Language.Default] = "Gross Revenue"
            },
            ["net_revenue"] = new()
            {
                [Language.Eng] = "Net Revenue",
                [Language.Vie] = "Doanh thu ròng",
                [Language.Default] = "Net Revenue"
            },
            ["total_gross_revenue"] = new()
            {
                [Language.Eng] = "Total Gross Revenue",
                [Language.Vie] = "Tổng doanh thu gộp",
                [Language.Default] = "Total Gross Revenue"
            },
            ["total_net_revenue"] = new()
            {
                [Language.Eng] = "Total Net Revenue",
                [Language.Vie] = "Tổng doanh thu ròng",
                [Language.Default] = "Total Net Revenue"
            },
            ["platform_fee"] = new()
            {
                [Language.Eng] = "Platform Fee",
                [Language.Vie] = "Phí nền tảng",
                [Language.Default] = "Platform Fee"
            },
            ["average_revenue_per_event"] = new()
            {
                [Language.Eng] = "Average Revenue per Event",
                [Language.Vie] = "Doanh thu trung bình/sự kiện",
                [Language.Default] = "Average Revenue per Event"
            },
            ["financial_overview"] = new()
            {
                [Language.Eng] = "Financial Overview",
                [Language.Vie] = "Tổng quan tài chính",
                [Language.Default] = "Financial Overview"
            },
            ["ticket_statistics"] = new()
            {
                [Language.Eng] = "Ticket Statistics",
                [Language.Vie] = "Thống kê vé",
                [Language.Default] = "Ticket Statistics"
            },
            ["tickets_available"] = new()
            {
                [Language.Eng] = "Tickets Available",
                [Language.Vie] = "Vé còn lại",
                [Language.Default] = "Tickets Available"
            },
            ["sales_performance"] = new()
            {
                [Language.Eng] = "Sales Performance",
                [Language.Vie] = "Hiệu suất bán hàng",
                [Language.Default] = "Sales Performance"
            },
            ["performance_summary"] = new()
            {
                [Language.Eng] = "PERFORMANCE SUMMARY",
                [Language.Vie] = "TÓM TẮT HIỆU SUẤT",
                [Language.Default] = "PERFORMANCE SUMMARY"
            },
            ["total_revenue_from_tickets"] = new()
            {
                [Language.Eng] = "Total Revenue from Tickets",
                [Language.Vie] = "Tổng doanh thu từ vé",
                [Language.Default] = "Total Revenue from Tickets"
            },
            ["average_tickets_per_event"] = new()
            {
                [Language.Eng] = "Average Tickets per Event",
                [Language.Vie] = "Trung bình vé/sự kiện",
                [Language.Default] = "Average Tickets per Event"
            },
            ["tickets_created"] = new()
            {
                [Language.Eng] = "Tickets Created",
                [Language.Vie] = "Vé đã tạo",
                [Language.Default] = "Tickets Created"
            },
            ["sell_through_rate"] = new()
            {
                [Language.Eng] = "Sell-through Rate",
                [Language.Vie] = "Tỷ lệ bán thành công",
                [Language.Default] = "Sell-through Rate"
            },
            ["average_price"] = new()
            {
                [Language.Eng] = "Average Price",
                [Language.Vie] = "Giá trung bình",
                [Language.Default] = "Average Price"
            },
            ["comprehensive_dashboard"] = new()
            {
                [Language.Eng] = "COMPREHENSIVE DASHBOARD",
                [Language.Vie] = "BẢNG ĐIỀU KHIỂN TỔNG HỢP",
                [Language.Default] = "COMPREHENSIVE DASHBOARD"
            },
            ["overview"] = new()
            {
                [Language.Eng] = "OVERVIEW",
                [Language.Vie] = "TỔNG QUAN",
                [Language.Default] = "OVERVIEW"
            },
            ["financial_performance"] = new()
            {
                [Language.Eng] = "FINANCIAL PERFORMANCE",
                [Language.Vie] = "HIỆU SUẤT TÀI CHÍNH",
                [Language.Default] = "FINANCIAL PERFORMANCE"
            },
            ["ticket_performance"] = new()
            {
                [Language.Eng] = "TICKET PERFORMANCE",
                [Language.Vie] = "HIỆU SUẤT VÉ",
                [Language.Default] = "TICKET PERFORMANCE"
            },
            ["days_until_event"] = new()
            {
                [Language.Eng] = "Days Until Event",
                [Language.Vie] = "Ngày đến sự kiện",
                [Language.Default] = "Days Until Event"
            },
            ["generic_data_export"] = new()
            {
                [Language.Eng] = "Generic Data Export",
                [Language.Vie] = "Xuất dữ liệu tổng quát",
                [Language.Default] = "Generic Data Export"
            },
            ["raw_data_format"] = new()
            {
                [Language.Eng] = "Raw Data Format",
                [Language.Vie] = "Định dạng dữ liệu thô",
                [Language.Default] = "Raw Data Format"
            },
            ["error_parsing_dashboard"] = new()
            {
                [Language.Eng] = "Error parsing dashboard data",
                [Language.Vie] = "Lỗi phân tích dữ liệu bảng điều khiển",
                [Language.Default] = "Error parsing dashboard data"
            },
            ["draft"] = new()
            {
                [Language.Eng] = "Draft",
                [Language.Vie] = "Bản nháp",
                [Language.Default] = "Draft"
            },
            ["pending_approval"] = new()
            {
                [Language.Eng] = "Pending Approval",
                [Language.Vie] = "Chờ phê duyệt",
                [Language.Default] = "Pending Approval"
            },
            ["approved"] = new()
            {
                [Language.Eng] = "Approved",
                [Language.Vie] = "Đã phê duyệt",
                [Language.Default] = "Approved"
            },
            ["active"] = new()
            {
                [Language.Eng] = "Active",
                [Language.Vie] = "Đang hoạt động",
                [Language.Default] = "Active"
            },
            ["completed"] = new()
            {
                [Language.Eng] = "Completed",
                [Language.Vie] = "Đã hoàn thành",
                [Language.Default] = "Completed"
            },
            ["cancelled"] = new()
            {
                [Language.Eng] = "Cancelled",
                [Language.Vie] = "Đã hủy",
                [Language.Default] = "Cancelled"
            },
            ["rejected"] = new()
            {
                [Language.Eng] = "Rejected",
                [Language.Vie] = "Đã từ chối",
                [Language.Default] = "Rejected"
            },
            ["unknown"] = new()
            {
                [Language.Eng] = "Unknown",
                [Language.Vie] = "Không xác định",
                [Language.Default] = "Unknown"
            },
            ["summary"] = new()
            {
                [Language.Eng] = "SUMMARY",
                [Language.Vie] = "TÓM TẮT",
                [Language.Default] = "SUMMARY"
            },
            ["today"] = new()
            {
                [Language.Eng] = "Today",
                [Language.Vie] = "Hôm nay",
                [Language.Default] = "Today"
            },
            ["this_week"] = new()
            {
                [Language.Eng] = "This Week",
                [Language.Vie] = "Tuần này",
                [Language.Default] = "This Week"
            },
            ["this_month"] = new()
            {
                [Language.Eng] = "This Month",
                [Language.Vie] = "Tháng này",
                [Language.Default] = "This Month"
            },
            ["this_year"] = new()
            {
                [Language.Eng] = "This Year",
                [Language.Vie] = "Năm này",
                [Language.Default] = "This Year"
            }
        };

        public static string GetText(string key, Language language = Language.Default)
        {
            if (_translations.TryGetValue(key, out var translations))
            {
                if (translations.TryGetValue(language, out var text))
                {
                    return text;
                }
                // Fallback to English if language not found
                if (translations.TryGetValue(Language.Eng, out var englishText))
                {
                    return englishText;
                }
                // Final fallback to Default
                if (translations.TryGetValue(Language.Default, out var defaultText))
                {
                    return defaultText;
                }
            }
            
            // Return key if translation not found
            return key;
        }
    }
} 