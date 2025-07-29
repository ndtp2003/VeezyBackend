# Category Search & Filter Endpoint

## Tổng quan

Endpoint `GetCategoriesByPaginateAsync` trong `CategoryController.cs` đã được cập nhật để hỗ trợ tìm kiếm và lọc categories với thông tin từ `Category` collection.

## Endpoint

### GetCategoriesByPaginateAsync
```
GET /api/Category/getCategoriesByPaginate
```

**Query Parameters:**
- `searchTerm` (string, optional): Tìm kiếm theo CategoryName và CategoryDescription
- `page` (int, default: 1): Trang hiện tại
- `pageSize` (int, default: 10): Số lượng item mỗi trang
- `sortBy` (string, optional): Sắp xếp theo field (categoryname, categorydescription)
- `sortDescending` (bool, default: false): Thứ tự sắp xếp

## Response Format

Endpoint trả về `CategoryResponseDto` với thông tin từ Category:

```json
{
  "flag": true,
  "code": 200,
  "data": {
    "items": [
      {
        "categoryId": "guid",
        "categoryName": "string",
        "categoryDescription": "string"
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
- Sắp xếp theo **CategoryName** (tăng dần - A-Z)

**Khi chỉ định sortBy:**
- `categoryname`: Sắp xếp theo CategoryName
- `categorydescription`: Sắp xếp theo CategoryDescription

## Ví dụ sử dụng

### Tìm kiếm category theo tên
```
GET /api/Category/getCategoriesByPaginate?searchTerm=Music&page=1&pageSize=20
```

### Tìm kiếm category theo mô tả
```
GET /api/Category/getCategoriesByPaginate?searchTerm=concert&page=1&pageSize=10
```

### Sắp xếp theo tên giảm dần
```
GET /api/Category/getCategoriesByPaginate?sortBy=categoryname&sortDescending=true&page=1&pageSize=50
```

### Lấy tất cả categories (không filter)
```
GET /api/Category/getCategoriesByPaginate?page=1&pageSize=100
```

## Lưu ý

1. **URL Encoding**: Các tham số `searchTerm` sẽ được URL decode tự động
2. **Phân trang**: Endpoint hỗ trợ phân trang hoàn chỉnh
3. **Authorization**: Endpoint này không yêu cầu authorization (đã comment)
4. **SignalR**: Endpoint sẽ gửi thông báo real-time "CategoryListFetched" khi hoàn thành
5. **Search Logic**: Tìm kiếm theo cả CategoryName và CategoryDescription (OR logic)
6. **Case Insensitive**: Tìm kiếm không phân biệt chữ hoa/thường
7. **Performance**: Sử dụng MongoDB regex search hiệu quả

## Cấu trúc Category Entity

```csharp
public class Category
{
    public Guid CategoryId { get; set; }
    public string CategoryName { get; set; }
    public string? CategoryDescription { get; set; }
}
```

## Files đã cập nhật

1. **CategoryFilterDto.cs**: DTO mới cho filter parameters
2. **ICategoryService.cs**: Thêm method `GetCategoriesWithFilterAsync`
3. **ICategoryRepository.cs**: Thêm method `GetCategoriesWithFilterAsync`
4. **CategoryRepository.cs**: Implement search/filter logic với MongoDB
5. **CategoryService.cs**: Implement service layer logic
6. **CategoryController.cs**: Cập nhật endpoint với search/filter capabilities 