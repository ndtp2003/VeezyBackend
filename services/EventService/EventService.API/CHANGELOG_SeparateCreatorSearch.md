# Changelog - Separate Creator Search

## Tổng quan
Đã tách riêng tính năng tìm kiếm theo tên người tạo sự kiện thành một parameter riêng biệt `createdByFullName` để dễ sử dụng và rõ ràng hơn.

## Vấn đề

### ❌ **Vấn đề ban đầu**
- Tìm kiếm theo tên người tạo sự kiện được gộp chung với `searchTerm`
- Logic phức tạp và khó debug
- URL encoding có thể gây nhầm lẫn

### 🔍 **Phân tích vấn đề**
- `searchTerm` tìm kiếm trong: `eventName`, `eventDescription`, `eventLocation`
- Tìm kiếm theo tên người tạo cần join với User collection
- Việc gộp chung làm logic phức tạp và khó maintain

## Giải pháp

### ✅ **Tách riêng thành 2 parameters**
1. **`searchTerm`**: Tìm kiếm trong thông tin sự kiện
2. **`createdByFullName`**: Tìm kiếm theo tên người tạo sự kiện

### 🔧 **Thay đổi kỹ thuật**

#### 1. HomeEventsFilterDto
```csharp
public class HomeEventsFilterDto
{
    // Search filter - tìm kiếm theo tên, mô tả, địa điểm
    public string? SearchTerm { get; set; }
    
    // Creator filter - tìm kiếm theo tên người tạo sự kiện
    public string? CreatedByFullName { get; set; }
    
    // ... other properties
}
```

#### 2. EventController
```csharp
[HttpGet("home")]
public async Task<ActionResult<ApiResponse<PaginatedResponseDto<EventResponseDto>>>> GetHomeEvents(
    [FromQuery] PaginationRequestDto pagination,
    [FromQuery] string? searchTerm = null,
    [FromQuery] string? createdByFullName = null,  // NEW
    [FromQuery] List<string>? categoryIds = null,
    [FromQuery] string? location = null,
    [FromQuery] bool onlyUpcoming = false,
    [FromQuery] string? sortBy = "StartAt",
    [FromQuery] bool sortDescending = false)
```

#### 3. EventRepository - MongoDB Aggregation
```javascript
// Search term (event info only)
if (searchTerm) {
    $match: {
        $or: [
            { eventName: regex },
            { eventDescription: regex },
            { eventLocation: regex }
        ]
    }
}

// Creator fullName (separate)
if (createdByFullName) {
    $match: {
        "creator.fullName": regex
    }
}
```

## API Usage

### 🔍 **Tìm kiếm theo tên sự kiện**
```bash
GET /api/event/home?searchTerm=concert&Page=1&PageSize=5
```

### 👤 **Tìm kiếm theo tên người tạo**
```bash
GET /api/event/home?createdByFullName=Tống Văn Định&Page=1&PageSize=5
```

### 🔍 **Kết hợp cả hai**
```bash
GET /api/event/home?searchTerm=music&createdByFullName=Tống Văn Định&Page=1&PageSize=5
```

### 🌐 **URL Encoding**
```bash
# Tìm kiếm tên người tạo với URL encoding
GET /api/event/home?createdByFullName=T%E1%BB%91ng%20V%C4%83n%20%C4%90%E1%BB%8Bnh&Page=1&PageSize=5
```

## Lợi ích

### ✅ **Ưu điểm**
1. **Rõ ràng**: Mỗi parameter có mục đích cụ thể
2. **Dễ sử dụng**: Frontend có thể tạo UI riêng cho từng loại tìm kiếm
3. **Dễ debug**: Logic tách biệt, dễ troubleshoot
4. **Hiệu quả**: Không cần join User collection khi chỉ tìm kiếm thông tin sự kiện
5. **Linh hoạt**: Có thể kết hợp hoặc sử dụng riêng lẻ

### 🔧 **Technical Benefits**
1. **Performance**: Tối ưu query dựa trên loại tìm kiếm
2. **Maintainability**: Code dễ đọc và maintain
3. **Extensibility**: Dễ dàng thêm các loại tìm kiếm khác

## Files đã cập nhật

### 1. HomeEventsFilterDto.cs
- **Add**: `CreatedByFullName` property
- **Purpose**: Tách riêng tìm kiếm theo tên người tạo

### 2. EventController.cs
- **Add**: `createdByFullName` parameter
- **Add**: URL decode logic cho cả hai parameters
- **Update**: Filter construction

### 3. EventRepository.cs
- **Update**: `GetHomeEventsWithUserSearchAsync` method
- **Separate**: Search logic cho `searchTerm` và `createdByFullName`
- **Add**: Debug logging

## Testing

### Test Cases
1. **Search by event name only**: `searchTerm=concert`
2. **Search by creator name only**: `createdByFullName=Tống Văn Định`
3. **Combined search**: Both parameters
4. **URL encoding**: Test với Vietnamese characters
5. **Empty results**: Test với tên không tồn tại

### Example Test URLs
```bash
# Test 1: Tìm kiếm theo tên sự kiện
curl "GET /api/event/home?searchTerm=Summer&Page=1&PageSize=5"

# Test 2: Tìm kiếm theo tên người tạo
curl "GET /api/event/home?createdByFullName=Tống Văn Định&Page=1&PageSize=5"

# Test 3: Kết hợp
curl "GET /api/event/home?searchTerm=music&createdByFullName=Tống Văn Định&Page=1&PageSize=5"
```

## Migration Notes

### 🔄 **Backward Compatibility**
- `searchTerm` vẫn hoạt động như cũ
- Không ảnh hưởng đến existing functionality
- Có thể sử dụng song song với parameter mới

### 📝 **Frontend Recommendations**
1. **Tạo 2 ô tìm kiếm riêng biệt**:
   - Ô 1: "Tìm kiếm sự kiện" (searchTerm)
   - Ô 2: "Tìm kiếm theo người tạo" (createdByFullName)

2. **UI/UX**:
   - Placeholder rõ ràng cho từng ô
   - Có thể sử dụng autocomplete cho tên người tạo
   - Hiển thị kết quả với highlight

3. **URL Structure**:
   - Sử dụng URL encoding cho Vietnamese characters
   - Maintain query parameters trong browser history

## Kết luận

Việc tách riêng tìm kiếm theo tên người tạo thành parameter `createdByFullName` đã cải thiện đáng kể tính rõ ràng và dễ sử dụng của API. Logic tách biệt giúp dễ debug và maintain, đồng thời cung cấp flexibility cho frontend trong việc thiết kế UI. 