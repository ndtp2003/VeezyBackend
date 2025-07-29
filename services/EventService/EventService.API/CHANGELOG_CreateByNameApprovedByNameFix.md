# Changelog - CreateByName & ApprovedByName Fix

## Tổng quan
Đã sửa lỗi `createByName` và `approvedByName` bị `null` trong response của các endpoint lấy danh sách sự kiện.

## Vấn đề

### ❌ **Lỗi ban đầu**
- `createByName` và `approvedByName` trong response đều bị `null`
- Nguyên nhân: Các method trong `EventService` sử dụng `PaginateEvents` thay vì `PaginateEventsWithDetailsAsync`
- `PaginateEvents` chỉ gọi `EventMappingProfile.MapToResponseDto` mà không có logic để lấy tên người tạo và người approve

### 🔍 **Phân tích vấn đề**
- **PaginateEvents**: Chỉ map basic event data, không lấy thông tin user
- **PaginateEventsWithDetailsAsync**: Có logic để lấy `createByName` và `approvedByName` thông qua `EventMappingProfile.MapToResponseDtoWithDetailsAsync`

## Giải pháp

### ✅ **Sửa lỗi**
Thay đổi tất cả các method trong `EventService` từ:
```csharp
// SAI - Không có thông tin user
var paginatedEvents = PaginateEvents(events, pagination);
```

Thành:
```csharp
// ĐÚNG - Có thông tin user
var paginatedEvents = await PaginateEventsWithDetailsAsync(events, pagination);
```

## Files đã cập nhật

### 1. EventService.cs
Các method đã được sửa:

#### ✅ **Đã sửa:**
- `GetHomeEventsAsync()` - Sử dụng `PaginateEventsWithDetailsAsync`
- `GetEventsByCreatorAsync()` - Sử dụng `PaginateEventsWithDetailsAsync`
- `GetManagedEventsAsync()` - Sử dụng `PaginateEventsWithDetailsAsync`
- `GetPendingEventsAsync()` - Sử dụng `PaginateEventsWithDetailsAsync`
- `GetApprovedEventsAsync()` - Sử dụng `PaginateEventsWithDetailsAsync`
- `GetRejectedEventsAsync()` - Sử dụng `PaginateEventsWithDetailsAsync`
- `GetEventsByCategoryAsync()` - Sử dụng `PaginateEventsWithDetailsAsync`
- `SearchEventsAsync()` - Sử dụng `PaginateEventsWithDetailsAsync`
- `GetAllEventsAsync()` - Sử dụng `PaginateEventsWithDetailsAsync`
- `GetCanceledEventsAsync()` - Sử dụng `PaginateEventsWithDetailsAsync`
- `GetEventsByAccountIdAsync()` - Sử dụng `PaginateEventsWithDetailsAsync`
- `GetCompletedEventsAsync()` - Sử dụng `PaginateEventsWithDetailsAsync`
- `GetCompletedEventsByUserAsync()` - Sử dụng `PaginateEventsWithDetailsAsync`

## Technical Details

### 🔧 **Logic Mapping**
```csharp
// PaginateEvents (SAI)
private PaginatedResponseDto<EventResponseDto> PaginateEvents(List<Event> events, PaginationRequestDto pagination)
{
    var paginatedItems = events
        .Select(EventMappingProfile.MapToResponseDto)  // ❌ Chỉ map basic data
        .ToList();
}

// PaginateEventsWithDetailsAsync (ĐÚNG)
private async Task<PaginatedResponseDto<EventResponseDto>> PaginateEventsWithDetailsAsync(List<Event> events, PaginationRequestDto pagination)
{
    foreach (var @event in paginatedEvents)
    {
        var eventDto = await EventMappingProfile.MapToResponseDtoWithDetailsAsync(@event, _eventRepository);  // ✅ Map với user details
        paginatedItems.Add(eventDto);
    }
}
```

### 📊 **EventMappingProfile Methods**
- **MapToResponseDto**: Chỉ map basic event fields, không lấy user names
- **MapToResponseDtoWithDetailsAsync**: Lấy thêm `createByName` và `approvedByName` từ User collection

## Database Schema

### Event Collection
```json
{
  "_id": "event123",
  "eventName": "Music Festival",
  "createdBy": "550e8400-e29b-41d4-a716-446655440000",  // userId
  "approvedBy": "550e8400-e29b-41d4-a716-446655440001", // userId
  "isApproved": "Approved"
}
```

### User Collection
```json
{
  "_id": "550e8400-e29b-41d4-a716-446655440000",
  "fullName": "Nguyen Van A",
  "email": "nguyenvana@example.com"
}
```

### Response Before Fix
```json
{
  "eventId": "event123",
  "eventName": "Music Festival",
  "createdBy": "550e8400-e29b-41d4-a716-446655440000",
  "createByName": null,        // ❌ Null
  "approvedBy": "550e8400-e29b-41d4-a716-446655440001",
  "approvedByName": null       // ❌ Null
}
```

### Response After Fix
```json
{
  "eventId": "event123",
  "eventName": "Music Festival",
  "createdBy": "550e8400-e29b-41d4-a716-446655440000",
  "createByName": "Nguyen Van A",     // ✅ Có tên
  "approvedBy": "550e8400-e29b-41d4-a716-446655440001",
  "approvedByName": "Tran Thi B"      // ✅ Có tên
}
```

## Tác động

### ✅ **Lợi ích**
- **Complete Data**: Response giờ đây có đầy đủ thông tin user names
- **Better UX**: Frontend có thể hiển thị tên người tạo và người approve
- **Consistent API**: Tất cả endpoints đều trả về data format nhất quán

### 🔧 **Technical Impact**
- **Performance**: Có thể chậm hơn một chút do phải query User collection
- **Functionality**: Tất cả endpoints giờ đây hoạt động đúng
- **Backward Compatibility**: Không ảnh hưởng đến existing functionality

## Testing

### Test Cases
1. **GetHomeEvents**: Kiểm tra `createByName` và `approvedByName` không null
2. **GetPendingEvents**: Kiểm tra `createByName` có tên người tạo
3. **GetApprovedEvents**: Kiểm tra cả `createByName` và `approvedByName`
4. **SearchEvents**: Kiểm tra tất cả events trong search results
5. **All Other Endpoints**: Kiểm tra tất cả endpoints khác

### Example Test Queries
```bash
# Test home events
curl "GET /api/event/home?Page=1&PageSize=10"

# Test pending events
curl "GET /api/event/pending?Page=1&PageSize=10"

# Test search events
curl "GET /api/event/search?searchTerm=music&Page=1&PageSize=10"
```

## Lessons Learned

### 📚 **Key Insights**
1. **Always use the right mapping method**: Phân biệt rõ giữa basic mapping và detailed mapping
2. **Consistent data structure**: Đảm bảo tất cả endpoints trả về cùng format data
3. **Test thoroughly**: Test kỹ lưỡng để phát hiện missing data

### 🔍 **Best Practices**
1. **Use descriptive method names**: `PaginateEventsWithDetailsAsync` rõ ràng hơn `PaginateEvents`
2. **Document data requirements**: Ghi chép rõ ràng yêu cầu về data structure
3. **Review all similar methods**: Khi sửa một method, kiểm tra tất cả methods tương tự

## Kết luận

Việc sửa lỗi `createByName` và `approvedByName` bị null đã đảm bảo tất cả endpoints trả về đầy đủ thông tin user names. Đây là một ví dụ quan trọng về việc cần sử dụng đúng method mapping để có được data đầy đủ và nhất quán. 