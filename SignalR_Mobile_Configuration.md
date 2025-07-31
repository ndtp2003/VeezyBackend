# Hướng dẫn cấu hình SignalR cho Mobile Team

## Thông tin cập nhật về SignalR Endpoint

### 1. Endpoint hiện tại
- **URL:** `http://localhost:5000/hubs/mobile-notifications`
- **Port:** 5000 (Gateway)
- **Hub name:** `MobileNotificationHub`

### 2. Thay đổi quan trọng đã thực hiện
- ✅ **Đã loại bỏ route SignalR khỏi Ocelot** để tránh vòng lặp vô hạn
- ✅ **SignalR hub được map trực tiếp** trong Gateway, không qua Ocelot
- ✅ **CORS đã được cấu hình** cho React Native dev servers
- ✅ **JWT authentication** được hỗ trợ cho SignalR

### 3. Cấu hình Mobile Client

#### React Native với @microsoft/signalr
```javascript
import * as signalR from "@microsoft/signalr";

const connection = new signalR.HubConnectionBuilder()
  .withUrl("http://localhost:5000/hubs/mobile-notifications?access_token=YOUR_JWT_TOKEN")
  .withAutomaticReconnect()
  .build();

// Lắng nghe các events
connection.on("ReceiveNotification", (notification) => {
  console.log("Received notification:", notification);
});

connection.on("CheckInStatusChanged", (data) => {
  console.log("Check-in status changed:", data);
});

connection.on("DashboardStatsUpdated", (stats) => {
  console.log("Dashboard stats updated:", stats);
});

connection.on("NewsUpdated", (news) => {
  console.log("News updated:", news);
});

connection.on("CheckInHistoryUpdated", (history) => {
  console.log("Check-in history updated:", history);
});

connection.on("QRCodeStatusChanged", (qrData) => {
  console.log("QR code status changed:", qrData);
});

connection.on("EventStatsUpdated", (eventStats) => {
  console.log("Event stats updated:", eventStats);
});

// Kết nối
await connection.start();
```

#### Authentication
Có 2 cách truyền JWT token:

**Option 1: Query string (Khuyến nghị)**
```javascript
.withUrl("http://localhost:5000/hubs/mobile-notifications?access_token=YOUR_JWT_TOKEN")
```

**Option 2: Header**
```javascript
.withUrl("http://localhost:5000/hubs/mobile-notifications")
// Token sẽ được truyền qua header Authorization: Bearer <token>
```

### 4. Danh sách SignalR Events

| Event Name | Payload | Trigger |
|------------|---------|---------|
| `ReceiveNotification` | Notification object | Khi có notification mới |
| `CheckInStatusChanged` | Check-in status data | Khi check-in status thay đổi |
| `DashboardStatsUpdated` | Dashboard statistics | Khi stats dashboard thay đổi |
| `NewsUpdated` | News object | Khi có news mới |
| `CheckInHistoryUpdated` | Check-in history | Khi lịch sử check-in thay đổi |
| `QRCodeStatusChanged` | QR code status | Khi QR code status thay đổi |
| `EventStatsUpdated` | Event statistics | Khi event stats thay đổi |

### 5. Cấu hình CORS

Backend đã cấu hình CORS cho các origin:
- `http://localhost:5173`
- `http://localhost:3000`
- `http://localhost:8081`
- `http://localhost:19006`

**Nếu test trên device thật:** Cần thêm IP của device vào CORS configuration.

### 6. Troubleshooting

#### Lỗi "WebSocket failed to connect"
- ✅ **Đã fix:** Loại bỏ route SignalR khỏi Ocelot
- ✅ **Đã fix:** Map SignalR hub trước Ocelot trong Program.cs

#### Lỗi CORS
- Kiểm tra IP của device có trong CORS config không
- Đảm bảo URL endpoint đúng

#### Lỗi Authentication
- Kiểm tra JWT token có hợp lệ không
- Đảm bảo token được truyền đúng cách (query string hoặc header)

### 7. Test Checklist

- [ ] Gateway build thành công
- [ ] Gateway chạy trên port 5000
- [ ] Mobile app có thể kết nối đến `http://localhost:5000/hubs/mobile-notifications`
- [ ] JWT token được truyền đúng cách
- [ ] Các SignalR events được nhận
- [ ] UI cập nhật realtime khi có events

### 8. Production Considerations

**Khi deploy production:**
1. Thay đổi URL từ `localhost` thành IP/domain thực tế
2. Cấu hình HTTPS nếu cần
3. Cấu hình reverse proxy (Nginx) cho WebSocket
4. Cấu hình sticky session nếu có multiple instances

### 9. Contact

Nếu gặp vấn đề, vui lòng cung cấp:
- Log lỗi từ mobile app
- IP của device (nếu test trên device thật)
- JWT token (để test authentication)

---

**Lưu ý:** Backend đã sẵn sàng cho realtime. Mobile team có thể bắt đầu test ngay! 