# Changelog - UserId vs AccountId Fix

## Tổng quan
Đã sửa lỗi phân biệt giữa `userId` và `accountId` trong MongoDB aggregation pipeline cho tính năng tìm kiếm theo user fullName.

## Vấn đề

### ❌ **Lỗi ban đầu**
- Sử dụng `foreignField: "accountId"` trong MongoDB lookup
- Điều này không đúng vì `Event.createdBy` lưu trữ `userId` (Guid), không phải `accountId` (string)

### 🔍 **Phân tích vấn đề**
- **Event.createdBy**: Lưu trữ `userId` (Guid được convert thành string)
- **Event.approvedBy**: Lưu trữ `userId` (Guid được convert thành string)
- **User._id**: Primary key của User collection (Guid)
- **User.accountId**: String identifier của user (khác với userId)

## Giải pháp

### ✅ **Sửa lỗi**
Thay đổi MongoDB aggregation pipeline từ:
```javascript
// SAI - Sử dụng accountId
{
  $lookup: {
    from: "users",
    localField: "createdBy",
    foreignField: "accountId",  // ❌ Sai
    as: "creator"
  }
}
```

Thành:
```javascript
// ĐÚNG - Sử dụng _id (userId)
{
  $lookup: {
    from: "users",
    localField: "createdBy",
    foreignField: "_id",        // ✅ Đúng
    as: "creator"
  }
}
```

## Database Schema

### Event Collection
```json
{
  "_id": "event123",
  "eventName": "Music Festival",
  "eventDescription": "Annual music event",
  "eventLocation": "Hanoi",
  "createdBy": "550e8400-e29b-41d4-a716-446655440000",  // userId (Guid string)
  "approvedBy": "550e8400-e29b-41d4-a716-446655440001", // userId (Guid string)
  "isApproved": "Approved"
}
```

### User Collection
```json
{
  "_id": "550e8400-e29b-41d4-a716-446655440000",        // userId (Guid)
  "accountId": "user123",                               // accountId (string)
  "fullName": "Nguyen Van A",
  "email": "nguyenvana@example.com"
}
```

### Join Logic
```javascript
// Event.createdBy (userId string) ↔ User._id (userId Guid)
// Ví dụ: "550e8400-e29b-41d4-a716-446655440000" ↔ "550e8400-e29b-41d4-a716-446655440000"
```

## Files đã cập nhật

### 1. EventRepository.cs
- **Method**: `GetEventsWithUserSearchAsync()`
- **Change**: `foreignField: "accountId"` → `foreignField: "_id"`

- **Method**: `GetHomeEventsWithUserSearchAsync()`
- **Change**: `foreignField: "accountId"` → `foreignField: "_id"`

### 2. CHANGELOG_UserFullNameSearch.md
- **Update**: Cập nhật documentation với thông tin chính xác về userId vs accountId
- **Add**: Section giải thích sự khác biệt giữa userId và accountId

## Tác động

### ✅ **Lợi ích**
- **Correct Join**: MongoDB lookup giờ đây hoạt động chính xác
- **Accurate Search**: Tìm kiếm theo user fullName hoạt động đúng
- **Data Integrity**: Đảm bảo tính toàn vẹn dữ liệu trong join operation

### 🔧 **Technical Impact**
- **Performance**: Không ảnh hưởng đến performance
- **Functionality**: Tính năng tìm kiếm hoạt động chính xác
- **Backward Compatibility**: Không ảnh hưởng đến existing functionality

## Testing

### Test Cases
1. **User Name Search**: Tìm kiếm theo tên người tạo sự kiện
2. **Event Name Search**: Tìm kiếm theo tên sự kiện (vẫn hoạt động)
3. **Combined Search**: Tìm kiếm kết hợp nhiều fields
4. **No Results**: Trường hợp không tìm thấy kết quả

### Example Test Queries
```bash
# Test user name search (giờ hoạt động chính xác)
curl "GET /api/event/home?searchTerm=Nguyen Van A"

# Test combined search
curl "GET /api/event/pending?searchTerm=concert&location=Hanoi"
```

## Lessons Learned

### 📚 **Key Insights**
1. **Always verify data types**: Kiểm tra kỹ kiểu dữ liệu của các fields trước khi join
2. **Understand business logic**: Hiểu rõ business logic về userId vs accountId
3. **Test thoroughly**: Test kỹ lưỡng với real data để đảm bảo join hoạt động đúng

### 🔍 **Best Practices**
1. **Document data relationships**: Ghi chép rõ ràng mối quan hệ giữa các collections
2. **Use meaningful field names**: Sử dụng tên field có ý nghĩa và nhất quán
3. **Validate assumptions**: Luôn validate các assumptions về data structure

## Kết luận

Việc sửa lỗi phân biệt userId và accountId đã đảm bảo tính năng tìm kiếm theo user fullName hoạt động chính xác. Đây là một ví dụ quan trọng về việc cần hiểu rõ data model và business logic trước khi implement technical solutions. 