# Changelog - User FullName Search Feature

## Tổng quan
Đã thêm tính năng tìm kiếm theo **tên người tạo sự kiện** (user fullName) vào tất cả các endpoints filter.

## Tính năng mới

### 🔍 **User FullName Search**
- **Trước**: Chỉ tìm kiếm trong các trường của Event (tên sự kiện, mô tả, địa điểm)
- **Sau**: Tìm kiếm thêm trong **tên người tạo sự kiện** (User.FullName)

### 📊 **Cách hoạt động**
- Sử dụng MongoDB Aggregation Pipeline với `$lookup` để join Event collection với User collection
- Tìm kiếm case-insensitive trong `creator.fullName` field
- Kết hợp với tìm kiếm hiện tại trong Event fields

## Endpoints được cập nhật

### 1. Home Events
- **Endpoint**: `GET /api/event/home`
- **Tìm kiếm**: EventName, EventDescription, EventLocation, **User.FullName**

### 2. Pending Events
- **Endpoint**: `GET /api/event/pending`
- **Tìm kiếm**: EventName, EventDescription, EventLocation, **User.FullName**

### 3. Approved Events
- **Endpoint**: `GET /api/event/approved`
- **Tìm kiếm**: EventName, EventDescription, EventLocation, **User.FullName**

### 4. Rejected Events
- **Endpoint**: `GET /api/event/rejected`
- **Tìm kiếm**: EventName, EventDescription, EventLocation, **User.FullName**

### 5. Canceled Events
- **Endpoint**: `GET /api/event/canceled`
- **Tìm kiếm**: EventName, EventDescription, EventLocation, **User.FullName**

### 6. Completed Events
- **Endpoint**: `GET /api/event/completedEvents`
- **Tìm kiếm**: EventName, EventDescription, EventLocation, **User.FullName**

## Technical Implementation

### 🔑 **UserId vs AccountId Distinction**
- **Event.createdBy**: Lưu trữ `userId` (Guid được convert thành string)
- **Event.approvedBy**: Lưu trữ `userId` (Guid được convert thành string)
- **User._id**: Primary key của User collection (Guid)
- **User.accountId**: String identifier của user (khác với userId)

### MongoDB Aggregation Pipeline
```javascript
// Lookup stage to join with users collection
{
  $lookup: {
    from: "users",
    localField: "createdBy",
    foreignField: "_id",
    as: "creator"
  }
}

// Unwind stage to flatten the creator array
{
  $unwind: {
    path: "$creator"
  }
}

// Match stage for search term (including user fullName)
{
  $match: {
    $or: [
      { eventName: { $regex: "searchTerm", $options: "i" } },
      { eventDescription: { $regex: "searchTerm", $options: "i" } },
      { eventLocation: { $regex: "searchTerm", $options: "i" } },
      { "creator.fullName": { $regex: "searchTerm", $options: "i" } }
    ]
  }
}
```

### Performance Optimization
- **Smart Routing**: Chỉ sử dụng aggregation pipeline khi có `searchTerm`
- **Simple Filter**: Sử dụng simple filter khi không có search để tối ưu performance
- **Indexing**: Đảm bảo có index trên `createdBy` và `accountId` fields

## Cách sử dụng

### Tìm kiếm theo tên người tạo sự kiện
```
GET /api/event/home?Page=1&PageSize=10&searchTerm=Nguyen Van A
```

### Tìm kiếm kết hợp
```
GET /api/event/pending?Page=1&PageSize=10&searchTerm=concert&location=Hanoi
```
*Kết quả sẽ bao gồm:*
- Sự kiện có tên chứa "concert"
- Sự kiện có mô tả chứa "concert"  
- Sự kiện có địa điểm chứa "concert"
- **Sự kiện được tạo bởi người có tên chứa "concert"**

### Ví dụ thực tế
```
GET /api/event/approved?Page=1&PageSize=10&searchTerm=John
```
*Sẽ tìm thấy:*
- Sự kiện có tên "John's Music Festival"
- Sự kiện có mô tả "Organized by John"
- Sự kiện ở "John Street"
- **Sự kiện được tạo bởi "John Smith"**

## Database Schema

### Event Collection
```json
{
  "_id": "event123",
  "eventName": "Music Festival",
  "eventDescription": "Annual music event",
  "eventLocation": "Hanoi",
  "createdBy": "user456-guid-string",
  "isApproved": "Approved"
}
```

### User Collection
```json
{
  "_id": "user456-guid-string",
  "accountId": "user456",
  "fullName": "Nguyen Van A",
  "email": "nguyenvana@example.com"
}
```

### Join Result
```json
{
  "_id": "event123",
  "eventName": "Music Festival",
  "eventDescription": "Annual music event", 
  "eventLocation": "Hanoi",
  "createdBy": "user456-guid-string",
  "creator": {
    "fullName": "Nguyen Van A",
    "email": "nguyenvana@example.com"
  }
}
```

## Benefits

### ✅ **Enhanced Search Experience**
- Người dùng có thể tìm kiếm theo tên người tổ chức sự kiện
- Tăng khả năng tìm kiếm và khám phá sự kiện
- Hỗ trợ tìm kiếm theo người quen hoặc tổ chức yêu thích

### ✅ **Better Event Discovery**
- Tìm kiếm sự kiện của một tổ chức cụ thể
- Khám phá sự kiện của người tổ chức nổi tiếng
- Tìm kiếm sự kiện theo tên công ty hoặc cá nhân

### ✅ **Admin & Manager Benefits**
- Admin có thể tìm kiếm sự kiện theo người tạo
- EventManager có thể tìm kiếm sự kiện của mình dễ dàng hơn
- Hỗ trợ quản lý và giám sát sự kiện

## Backward Compatibility

- **✅ Hoàn toàn backward compatible**
- **✅ Không ảnh hưởng đến existing functionality**
- **✅ Tất cả existing search queries vẫn hoạt động bình thường**
- **✅ Chỉ mở rộng thêm khả năng tìm kiếm**

## Performance Considerations

### Optimization Strategies
1. **Conditional Aggregation**: Chỉ sử dụng aggregation khi cần thiết
2. **Indexing**: Đảm bảo có index trên join fields
3. **Caching**: Có thể cache kết quả tìm kiếm phổ biến
4. **Pagination**: Luôn sử dụng pagination để giới hạn kết quả

### Monitoring
- Theo dõi performance của aggregation queries
- Monitor index usage và query execution time
- Alert khi query time vượt quá threshold

## Testing

### Test Cases
1. **Basic Search**: Tìm kiếm theo tên sự kiện
2. **User Name Search**: Tìm kiếm theo tên người tạo
3. **Combined Search**: Tìm kiếm kết hợp nhiều fields
4. **Case Insensitive**: Tìm kiếm không phân biệt hoa thường
5. **Partial Match**: Tìm kiếm theo từ khóa một phần
6. **No Results**: Trường hợp không tìm thấy kết quả
7. **Performance**: Test với dataset lớn

### Example Test Queries
```bash
# Test user name search
curl "GET /api/event/home?searchTerm=Nguyen"

# Test combined search  
curl "GET /api/event/pending?searchTerm=music&location=Hanoi"

# Test case insensitive
curl "GET /api/event/approved?searchTerm=JOHN"
```

## Future Enhancements

### Potential Improvements
1. **Fuzzy Search**: Hỗ trợ tìm kiếm mờ (typo tolerance)
2. **Search Suggestions**: Gợi ý từ khóa tìm kiếm
3. **Search Analytics**: Thống kê từ khóa tìm kiếm phổ biến
4. **Advanced Filters**: Filter theo nhiều tiêu chí user khác
5. **Search History**: Lưu lịch sử tìm kiếm của user

## Kết luận

Tính năng tìm kiếm theo user fullName đã được triển khai thành công, cung cấp trải nghiệm tìm kiếm toàn diện hơn cho người dùng. Tính năng này hoàn toàn backward compatible và được tối ưu hóa về performance để đảm bảo trải nghiệm người dùng tốt nhất. 