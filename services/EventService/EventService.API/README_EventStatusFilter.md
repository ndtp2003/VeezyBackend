# Event Status Filter API

Các endpoints theo trạng thái sự kiện đã được cập nhật để hỗ trợ filter và sorting.

## Các Endpoints

### 1. Pending Events (Sự kiện chờ duyệt)
```
GET /api/event/pending
```

### 2. Approved Events (Sự kiện đã duyệt)
```
GET /api/event/approved
```

### 3. Rejected Events (Sự kiện bị từ chối)
```
GET /api/event/rejected
```

### 4. Canceled Events (Sự kiện đã hủy)
```
GET /api/event/canceled
```

### 5. Completed Events (Sự kiện đã hoàn thành)
```
GET /api/event/completedEvents
```

## Parameters

### Pagination (Required)
- `Page` (int): Số trang (mặc định: 1)
- `PageSize` (int): Số lượng items mỗi trang (mặc định: 10, tối đa: 100)

### Search Filters (Optional)
- `searchTerm` (string): Tìm kiếm theo tên sự kiện, mô tả, hoặc địa điểm
- `createdByFullName` (string): Tìm kiếm theo tên người tạo sự kiện
- `categoryIds` (List<string>): Lọc theo danh sách category IDs
- `location` (string): Lọc theo địa điểm

### Date Range Filters (Optional)
- `startFrom` (DateTime): Sự kiện bắt đầu từ ngày này
- `startTo` (DateTime): Sự kiện bắt đầu đến ngày này
- `endFrom` (DateTime): Sự kiện kết thúc từ ngày này
- `endTo` (DateTime): Sự kiện kết thúc đến ngày này

### Creator Filter (Optional)
- `createdBy` (string): Lọc theo người tạo sự kiện

### Sort Options (Optional)
- `sortBy` (string): Sắp xếp theo trường (mặc định: "CreatedAt")
  - "CreatedAt": Theo thời gian tạo
  - "StartAt": Theo thời gian bắt đầu
  - "EventName": Theo tên sự kiện
  - "SoldTicketsCount": Theo số vé đã bán
- `sortDescending` (bool): Thứ tự sắp xếp (mặc định: true - mới nhất trước)

## Ví dụ sử dụng

### 1. Lấy tất cả sự kiện pending
```
GET /api/event/pending?Page=1&PageSize=10
```

### 2. Tìm kiếm sự kiện pending theo tên
```
GET /api/event/pending?Page=1&PageSize=10&searchTerm=concert
```

### 3. Lọc sự kiện approved theo category
```
GET /api/event/approved?Page=1&PageSize=10&categoryIds=cat1&categoryIds=cat2
```

### 4. Lọc sự kiện rejected theo địa điểm
```
GET /api/event/rejected?Page=1&PageSize=10&location=Hanoi
```

### 5. Lọc sự kiện canceled theo khoảng thời gian
```
GET /api/event/canceled?Page=1&PageSize=10&startFrom=2024-01-01&startTo=2024-12-31
```

### 6. Lọc sự kiện completed theo người tạo
```
GET /api/event/completedEvents?Page=1&PageSize=10&createdBy=user123
```

### 7. Sắp xếp sự kiện approved theo tên
```
GET /api/event/approved?Page=1&PageSize=10&sortBy=EventName&sortDescending=false
```

### 8. Kết hợp nhiều filter
```
GET /api/event/pending?Page=1&PageSize=10&searchTerm=music&location=Hanoi&categoryIds=cat1&startFrom=2024-01-01&sortBy=StartAt&sortDescending=true
```

## Authorization

- **Pending**: Chỉ Admin
- **Approved**: Public (không cần auth)
- **Rejected**: Admin, EventManager
- **Canceled**: Admin, EventManager
- **Completed**: Admin, EventManager (Admin thấy tất cả, EventManager chỉ thấy của mình)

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
        "eventName": "Tên sự kiện",
        "eventDescription": "Mô tả",
        "eventLocation": "Địa điểm",
        "startAt": "2024-01-01T10:00:00Z",
        "endAt": "2024-01-01T18:00:00Z",
        "isApproved": "Pending|Approved|Rejected",
        "isCancelled": false,
        "isActive": true,
        "createdAt": "2024-01-01T00:00:00Z",
        "createdBy": "user123",
        "categoryIds": ["cat1", "cat2"],
        "soldTicketsCount": 50
      }
    ],
    "totalItems": 100,
    "totalPages": 10,
    "currentPage": 1,
    "pageSize": 10,
    "hasPreviousPage": false,
    "hasNextPage": true
  }
}
```

## Lưu ý

- Tất cả các filter parameters đều là optional
- Nếu không truyền filter, sẽ trả về tất cả sự kiện theo trạng thái tương ứng
- Sắp xếp mặc định là theo thời gian tạo (CreatedAt) với thứ tự mới nhất trước
- Pagination là bắt buộc để tránh trả về quá nhiều dữ liệu 