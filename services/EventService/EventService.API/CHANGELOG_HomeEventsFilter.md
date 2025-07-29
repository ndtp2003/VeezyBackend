# Changelog - Home Events Filter Simplification

## Tổng quan
Endpoint `GET /api/event/home` đã được đơn giản hóa để dễ sử dụng hơn cho người dùng.

## Những thay đổi chính

### ✅ Đã đơn giản hóa
- **Giảm từ 15+ filter parameters xuống còn 6 parameters cơ bản**
- **Loại bỏ các filter phức tạp** như date range, tags, popularity filters
- **Tập trung vào những filter thực sự cần thiết** cho người dùng cuối

### 🔧 Filter mới (Đơn giản hóa)

#### 1. Search Filter
- `searchTerm` (string): Tìm kiếm theo tên, mô tả, địa điểm
- **Trước**: Phức tạp với nhiều options
- **Sau**: Chỉ cần 1 parameter duy nhất

#### 2. Category Filter  
- `categoryIds` (List<string>): Lọc theo nhiều categories
- **Trước**: `categoryIds` (List<string>) - phức tạp
- **Sau**: `categoryIds` (List<string>) - vẫn đơn giản nhưng hỗ trợ multiple

#### 3. Location Filter
- `location` (string): Lọc theo địa điểm
- **Giữ nguyên**: Vẫn đơn giản và hữu ích

#### 4. Time Filter
- `onlyUpcoming` (bool): Chỉ lấy sự kiện sắp diễn ra
- **Trước**: 4 options (onlyToday, onlyThisWeek, onlyThisMonth, onlyUpcoming)
- **Sau**: Chỉ 1 option quan trọng nhất

#### 5. Sort Options
- `sortBy`: "StartAt" hoặc "EventName"
- `sortDescending`: true/false
- **Trước**: 4 sort options phức tạp
- **Sau**: 2 sort options cơ bản

### ❌ Đã loại bỏ
- Date range filters (startFrom, startTo, endFrom, endTo)
- Tags filter
- Multiple categories filter
- Popularity filters (minSoldTickets, maxSoldTickets)
- Time-based filters phức tạp (onlyToday, onlyThisWeek, onlyThisMonth)
- Bank info filters
- Paid tickets filters

## Ví dụ sử dụng

### Trước (Phức tạp)
```
GET /api/event/home?Page=1&PageSize=10&searchTerm=concert&tags=music&tags=live&location=Hanoi&startFrom=2024-01-01&startTo=2024-12-31&categoryIds=cat1&categoryIds=cat2&onlyUpcoming=true&onlyToday=false&onlyThisWeek=false&onlyThisMonth=false&minSoldTickets=10&maxSoldTickets=100&sortBy=SoldTicketsCount&sortDescending=true&hasBankInfo=true&canSellPaidTickets=true
```

### Sau (Đơn giản)
```
GET /api/event/home?Page=1&PageSize=10&searchTerm=concert&location=Hanoi&categoryIds=cat1&onlyUpcoming=false&sortBy=StartAt&sortDescending=false
```

### Sau (Với multiple categories)
```
GET /api/event/home?Page=1&PageSize=10&searchTerm=concert&location=Hanoi&categoryIds=cat1&categoryIds=cat2&categoryIds=cat3&onlyUpcoming=false&sortBy=StartAt&sortDescending=false
```

## Lợi ích

### 🎯 Cho người dùng
- **Dễ hiểu**: Ít parameters hơn, logic rõ ràng
- **Dễ sử dụng**: Không cần hiểu nhiều options phức tạp
- **Nhanh chóng**: Tìm kiếm và filter nhanh hơn

### 🛠️ Cho developer
- **Code đơn giản hơn**: Ít logic phức tạp
- **Dễ maintain**: Ít edge cases
- **Performance tốt hơn**: Ít queries phức tạp

### 📱 Cho mobile app
- **UI đơn giản**: Ít controls trên giao diện
- **UX tốt hơn**: Người dùng không bị overwhelm
- **Loading nhanh**: Ít parameters = request nhẹ hơn

## Migration Guide

### Frontend cần cập nhật:
1. **Loại bỏ** các filter controls không còn cần thiết
2. **Cập nhật** API calls để sử dụng parameters mới
3. **Đơn giản hóa** UI/UX cho filter section

### Backward Compatibility:
- **Không có**: Endpoint cũ đã được thay thế hoàn toàn
- **Cần test**: Đảm bảo frontend hoạt động với API mới

## Files đã thay đổi

1. `HomeEventsFilterDto.cs` - Đơn giản hóa DTO
2. `EventRepository.cs` - Cập nhật filter logic
3. `EventController.cs` - Cập nhật endpoint parameters
4. `README_HomeEventsFilter.md` - Cập nhật documentation

## Cập nhật mới - Hỗ trợ Multiple Categories

### ✅ Thay đổi mới nhất
- **Hỗ trợ multiple categories**: Thay đổi từ `categoryId` (string) thành `categoryIds` (List<string>)
- **Linh hoạt hơn**: Người dùng có thể chọn nhiều categories cùng lúc
- **Vẫn đơn giản**: Chỉ thêm 1 parameter nhưng tăng tính linh hoạt

### 📝 Ví dụ sử dụng với multiple categories

```
# Lọc theo 1 category
GET /api/event/home?Page=1&PageSize=10&categoryIds=cat1

# Lọc theo nhiều categories
GET /api/event/home?Page=1&PageSize=10&categoryIds=cat1&categoryIds=cat2&categoryIds=cat3

# Kết hợp với các filter khác
GET /api/event/home?Page=1&PageSize=10&searchTerm=music&location=Hanoi&categoryIds=cat1&categoryIds=cat2&onlyUpcoming=true&sortBy=StartAt&sortDescending=false
```

### 🎯 Lợi ích của multiple categories
- **Tìm kiếm rộng hơn**: Có thể tìm sự kiện thuộc nhiều loại khác nhau
- **UX tốt hơn**: Người dùng không bị giới hạn chỉ 1 category
- **Linh hoạt**: Phù hợp với nhu cầu thực tế của người dùng

## Kết luận

Filter đã được đơn giản hóa từ **15+ parameters** xuống còn **6 parameters cơ bản** và **hỗ trợ multiple categories**, giúp người dùng dễ sử dụng hơn nhiều mà vẫn đáp ứng được các nhu cầu tìm kiếm và lọc chính. 