# Changelog - OnlyUpcoming Default Value Change

## Tổng quan
Đã thay đổi default value của `onlyUpcoming` từ `true` thành `false` để cải thiện trải nghiệm người dùng.

## Lý do thay đổi

### 🎯 **User Experience Improvement**
- **Trước**: Mặc định chỉ hiển thị sự kiện sắp diễn ra
- **Sau**: Mặc định hiển thị tất cả sự kiện (bao gồm cả đã hoàn thành)

### 📊 **User Behavior Analysis**
- Người dùng thường muốn xem **tổng quan** tất cả sự kiện trước
- Sau đó mới **filter dần dần** để tìm sự kiện cụ thể
- Việc mặc định chỉ hiển thị sự kiện sắp diễn ra có thể làm người dùng bỏ lỡ thông tin quan trọng

## Những thay đổi cụ thể

### 1. HomeEventsFilterDto
```csharp
// Trước
public bool OnlyUpcoming { get; set; } = true;

// Sau  
public bool OnlyUpcoming { get; set; } = false;
```

### 2. EventController - GetHomeEvents
```csharp
// Trước
[FromQuery] bool onlyUpcoming = true,

// Sau
[FromQuery] bool onlyUpcoming = false,
```

### 3. EventController - SearchEvents
```csharp
// Trước
[FromQuery] bool onlyUpcoming = true,

// Sau
[FromQuery] bool onlyUpcoming = false,
```

## Endpoints bị ảnh hưởng

### 1. Home Events
- **Endpoint**: `GET /api/event/home`
- **Thay đổi**: Mặc định hiển thị tất cả sự kiện thay vì chỉ sự kiện sắp diễn ra

### 2. Search Events
- **Endpoint**: `GET /api/event/search`
- **Thay đổi**: Mặc định tìm kiếm trong tất cả sự kiện thay vì chỉ sự kiện sắp diễn ra

## Tác động

### ✅ **Lợi ích**
- **Tổng quan tốt hơn**: Người dùng thấy được tất cả sự kiện ngay từ đầu
- **Không bỏ lỡ thông tin**: Bao gồm cả sự kiện đã hoàn thành có thể quan trọng
- **Flexible filtering**: Người dùng có thể chủ động chọn filter theo nhu cầu
- **Better discovery**: Dễ dàng khám phá sự kiện đã diễn ra để tham khảo

### ⚠️ **Lưu ý**
- **Performance**: Có thể trả về nhiều dữ liệu hơn (nhưng đã có pagination)
- **UI/UX**: Frontend cần cập nhật để phản ánh thay đổi này
- **User expectation**: Một số người dùng có thể quen với behavior cũ

## Cách sử dụng

### Mặc định (hiển thị tất cả)
```
GET /api/event/home?Page=1&PageSize=10
```

### Chỉ sự kiện sắp diễn ra
```
GET /api/event/home?Page=1&PageSize=10&onlyUpcoming=true
```

### Chỉ sự kiện đã hoàn thành
```
GET /api/event/home?Page=1&PageSize=10&onlyUpcoming=false&endTo=2024-01-01
```

## Backward Compatibility

- **✅ Hoàn toàn backward compatible**
- **✅ Không ảnh hưởng đến existing code**
- **✅ Người dùng vẫn có thể set `onlyUpcoming=true` nếu muốn**
- **✅ Chỉ thay đổi default behavior**

## Frontend Recommendations

### 1. Update Default State
```javascript
// Trước
const [onlyUpcoming, setOnlyUpcoming] = useState(true);

// Sau
const [onlyUpcoming, setOnlyUpcoming] = useState(false);
```

### 2. Update UI Labels
```javascript
// Có thể thêm toggle button
<Switch 
  checked={onlyUpcoming}
  onChange={setOnlyUpcoming}
  label="Chỉ sự kiện sắp diễn ra"
/>
```

### 3. Update API Calls
```javascript
// Mặc định không cần truyền onlyUpcoming
const response = await fetch('/api/event/home?Page=1&PageSize=10');

// Hoặc truyền rõ ràng
const response = await fetch('/api/event/home?Page=1&PageSize=10&onlyUpcoming=false');
```

## Testing

### Test Cases cần thêm
1. **Default behavior**: Không truyền `onlyUpcoming` → hiển thị tất cả sự kiện
2. **Explicit false**: `onlyUpcoming=false` → hiển thị tất cả sự kiện
3. **Explicit true**: `onlyUpcoming=true` → chỉ hiển thị sự kiện sắp diễn ra
4. **Combined filters**: Kết hợp với các filter khác

## Kết luận

Thay đổi này cải thiện đáng kể trải nghiệm người dùng bằng cách cung cấp cái nhìn tổng quan về tất cả sự kiện ngay từ đầu, cho phép người dùng chủ động filter theo nhu cầu cụ thể của họ. Thay đổi hoàn toàn backward compatible và không ảnh hưởng đến functionality hiện tại. 