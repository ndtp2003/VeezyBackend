# DiscountCode Search & Filter Endpoint

## Tổng quan

Endpoint `GetAllDiscountCodes` trong `DiscountCodeController.cs` đã được cập nhật để hỗ trợ tìm kiếm và lọc discount codes với thông tin từ `DiscountCode` collection.

## Endpoint

### GetAllDiscountCodes
```
GET /api/DiscountCode
```

**Query Parameters:**
- `searchTerm` (string, optional): Tìm kiếm theo Code
- `eventId` (string, optional): Lọc theo Event ID
- `discountType` (DiscountType, optional): Lọc theo loại discount (Percentage, Fixed)
- `isExpired` (bool, optional): Lọc theo trạng thái hết hạn
- `isAvailable` (bool, optional): Lọc theo trạng thái khả dụng (đơn giản hóa: chỉ kiểm tra hết hạn)
- `page` (int, default: 1): Trang hiện tại
- `pageSize` (int, default: 10): Số lượng item mỗi trang
- `sortBy` (string, optional): Sắp xếp theo field (code, value, expiredat, createdat, usedcount, maxusage)
- `sortDescending` (bool, default: true): Thứ tự sắp xếp

## Response Format

Endpoint trả về `DiscountCodeResponseDto` với thông tin từ DiscountCode:

```json
{
  "flag": true,
  "code": 200,
  "data": {
    "items": [
      {
        "discountId": "guid",
        "eventId": "string",
        "code": "string",
        "discountType": "Percentage|Fixed",
        "value": 10.0,
        "minimum": 100.0,
        "maximum": 1000.0,
        "maxUsage": 100,
        "usedCount": 5,
        "expiredAt": "2025-12-31T23:59:59Z",
        "createdAt": "2025-01-01T00:00:00Z",
        "isExpired": false,
        "isAvailable": true,
        "remainingUsage": 95
      }
    ],
    "currentPage": 1,
    "pageSize": 10,
    "totalItems": 100,
    "totalPages": 10,
    "hasNextPage": true,
    "hasPreviousPage": false
  },
  "message": null
}
```

## Thứ tự ưu tiên hiển thị

**Mặc định (khi không chỉ định sortBy):**
- **Ưu tiên 1:** Sắp xếp theo **ExpiredAt** (giảm dần - ngày hết hạn xa nhất trước)
- **Ưu tiên 2:** Sau đó sắp xếp theo **CreatedAt** (mới nhất trước)

**Khi chỉ định sortBy:**
- `code`: Sắp xếp theo Code
- `value`: Sắp xếp theo Value (giá trị discount)
- `expiredat`: Sắp xếp theo ExpiredAt (ngày hết hạn)
- `createdat`: Sắp xếp theo CreatedAt (ngày tạo)
- `usedcount`: Sắp xếp theo UsedCount (số lần đã sử dụng)
- `maxusage`: Sắp xếp theo MaxUsage (số lần sử dụng tối đa)

## Ví dụ sử dụng

### Tìm kiếm discount code theo mã
```
GET /api/DiscountCode?searchTerm=SUMMER&page=1&pageSize=20
```

### Lọc theo event cụ thể
```
GET /api/DiscountCode?eventId=483da998-4fe9-462a-82b8-231569991311&page=1&pageSize=10
```

### Lọc theo loại discount
```
GET /api/DiscountCode?discountType=Percentage&page=1&pageSize=50
```

### Lọc discount codes chưa hết hạn
```
GET /api/DiscountCode?isExpired=false&page=1&pageSize=100
```

### Lọc discount codes khả dụng
```
GET /api/DiscountCode?isAvailable=true&page=1&pageSize=50
```

### Sắp xếp theo giá trị discount giảm dần
```
GET /api/DiscountCode?sortBy=value&sortDescending=true&page=1&pageSize=20
```

### Lọc theo event và sắp xếp theo ngày hết hạn
```
GET /api/DiscountCode?eventId=483da998-4fe9-462a-82b8-231569991311&sortBy=expiredat&sortDescending=false&page=1&pageSize=10
```

### Lấy tất cả discount codes (không filter)
```
GET /api/DiscountCode?page=1&pageSize=100
```

## Lưu ý

1. **URL Encoding**: Các tham số `searchTerm` sẽ được URL decode tự động
2. **Phân trang**: Endpoint hỗ trợ phân trang hoàn chỉnh
3. **Authorization**: Endpoint này không yêu cầu authorization
4. **SignalR**: Endpoint sẽ gửi thông báo real-time "DiscountCodeListFetched" khi hoàn thành
5. **Search Logic**: Tìm kiếm theo Code với regex case-insensitive
6. **IsAvailable Filter**: Được đơn giản hóa để chỉ kiểm tra hết hạn (không kiểm tra usage limit trong database)
7. **Performance**: Sử dụng MongoDB filter hiệu quả cho các trường cơ bản

## Cấu trúc DiscountCode Entity

```csharp
public class DiscountCode
{
    public Guid DiscountId { get; set; }
    public string EventId { get; set; }
    public string Code { get; set; }
    public DiscountType DiscountType { get; set; }
    public decimal Value { get; set; }
    public decimal? Minimum { get; set; }
    public decimal? Maximum { get; set; }
    public int MaxUsage { get; set; }
    public int UsedCount { get; set; }
    public DateTime ExpiredAt { get; set; }
    public DateTime CreatedAt { get; set; }
}
```

## DiscountType Enum

```csharp
public enum DiscountType
{
    Percentage,  // Giảm giá theo phần trăm
    Fixed        // Giảm giá cố định
}
```

## So sánh với các endpoints khác:

| Endpoint | Sort mặc định | Lý do |
|----------|---------------|-------|
| **DiscountCode** | **Còn hạn trước → CreatedAt (mới nhất)** | Discount codes còn hạn quan trọng hơn |
| **Category** | **CategoryName (A-Z)** | Dễ tìm kiếm theo tên |
| **User Management** | **IsOnline (true trước) → CreatedAt (mới nhất)** | Online users quan trọng hơn |
| **Event** | **StartAt (tăng dần)** | Events sắp diễn ra quan trọng hơn |
| **News** | **CreatedAt (mới nhất trước)** | Tin tức mới quan trọng hơn |

## Files đã cập nhật

1. **DiscountCodeFilterDto.cs**: DTO mới cho filter parameters
2. **IDiscountCodeService.cs**: Thêm method `GetDiscountCodesWithFilterAsync`
3. **IDiscountCodeRepository.cs**: Thêm method `GetDiscountCodesWithFilterAsync`
4. **DiscountCodeRepository.cs**: Implement search/filter logic với MongoDB
5. **DiscountCodeService.cs**: Implement service layer logic
6. **DiscountCodeController.cs**: Cập nhật endpoint với search/filter capabilities 