# Home Events Filter API - Đơn giản hóa

Endpoint `GET /api/event/home` đã được đơn giản hóa để dễ sử dụng hơn.

## Endpoint

```
GET /api/event/home
```

## Parameters

### Pagination (Required)
- `Page` (int): Số trang (mặc định: 1)
- `PageSize` (int): Số lượng items mỗi trang (mặc định: 10, tối đa: 100)

### Search Filters (Optional)
- `searchTerm` (string): Tìm kiếm theo tên sự kiện, mô tả, hoặc địa điểm
- `createdByFullName` (string): Tìm kiếm theo tên người tạo sự kiện

### Category Filter (Optional)
- `categoryIds` (List<string>): Lọc theo danh sách category IDs (có thể chọn nhiều)

### Location Filter (Optional)
- `location` (string): Lọc theo địa điểm

### Time Filter (Optional)
- `onlyUpcoming` (bool): Chỉ lấy sự kiện sắp diễn ra (mặc định: false)

### Sort Options (Optional)
- `sortBy` (string): Sắp xếp theo trường (mặc định: "StartAt")
  - "StartAt": Theo thời gian bắt đầu
  - "EventName": Theo tên sự kiện
- `sortDescending` (bool): Sắp xếp giảm dần (mặc định: false)

## Examples

### 1. Lấy tất cả sự kiện (không filter)
```
GET /api/event/home?Page=1&PageSize=10
```

### 2. Tìm kiếm theo từ khóa
```
GET /api/event/home?Page=1&PageSize=10&searchTerm=concert
```

### 2.1. Tìm kiếm theo tên người tạo
```
GET /api/event/home?Page=1&PageSize=10&createdByFullName=Tống Văn Định
```

### 2.2. Kết hợp tìm kiếm
```
GET /api/event/home?Page=1&PageSize=10&searchTerm=music&createdByFullName=Tống Văn Định
```

### 3. Lọc theo địa điểm
```
GET /api/event/home?Page=1&PageSize=10&location=Hanoi
```

### 4. Lọc theo category
```
GET /api/event/home?Page=1&PageSize=10&categoryIds=category123
```

### 4.1. Lọc theo nhiều categories
```
GET /api/event/home?Page=1&PageSize=10&categoryIds=category123&categoryIds=category456&categoryIds=category789
```

### 5. Sắp xếp theo tên sự kiện (A-Z)
```
GET /api/event/home?Page=1&PageSize=10&sortBy=EventName&sortDescending=false
```

### 6. Sắp xếp theo thời gian (mới nhất trước)
```
GET /api/event/home?Page=1&PageSize=10&sortBy=StartAt&sortDescending=true
```

### 7. Kết hợp nhiều filter
```
GET /api/event/home?Page=1&PageSize=10&searchTerm=music&createdByFullName=Tống Văn Định&location=Hanoi&categoryIds=category123&onlyUpcoming=true
```

### 8. Kết hợp nhiều filter với multiple categories
```
GET /api/event/home?Page=1&PageSize=10&searchTerm=music&createdByFullName=Tống Văn Định&location=Hanoi&categoryIds=category123&categoryIds=category456&onlyUpcoming=true&sortBy=StartAt&sortDescending=false
```

## Response Format

```json
{
  "flag": true,
  "code": 200,
  "message": "Success",
  "data": {
    "items": [
      {
        "eventId": "guid",
        "eventName": "Event Name",
        "eventDescription": "Event Description",
        "eventCoverImageUrl": "image_url",
        "eventLocation": "Location",
        "startAt": "2024-01-01T10:00:00Z",
        "endAt": "2024-01-01T12:00:00Z",
        "tags": ["tag1", "tag2"],
        "categoryIds": ["category1", "category2"],
        "isApproved": "Approved",
        "isActive": true,
        "isCancelled": false,
        "createdBy": "user_id",
        "createdAt": "2024-01-01T00:00:00Z",
        "soldTicketsCount": 100
      }
    ],
    "currentPage": 1,
    "pageSize": 10,
    "totalItems": 50,
    "totalPages": 5,
    "hasNextPage": true,
    "hasPreviousPage": false
  }
}
```

## Notes

- Tất cả các filter parameters đều là optional
- Nếu không truyền filter nào, endpoint sẽ trả về tất cả sự kiện đã được phê duyệt, đang hoạt động và chưa bị hủy
- Các filter sẽ được kết hợp với logic AND
- Sắp xếp mặc định là theo thời gian bắt đầu (StartAt) tăng dần
- Filter đã được đơn giản hóa để dễ sử dụng hơn cho người dùng 