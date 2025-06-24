# FeedbackService

FeedbackService là một microservice chuyên xử lý các chức năng báo cáo (report) trong hệ thống Veezy.

## Chức năng

### Report Management
- **Report Event**: Báo cáo sự kiện không phù hợp
- **Report Event Manager**: Báo cáo người quản lý sự kiện
- **Report Comment**: Báo cáo bình luận không phù hợp
- **Report News**: Báo cáo tin tức không phù hợp

### Notification Integration ✅
- **Admin Notification**: Tự động gửi thông báo cho tất cả admin khi có report mới
- **Real-time Notification**: Sử dụng SignalR để gửi thông báo real-time
- **Database Storage**: Lưu trữ notification trong MongoDB collection "Notifications"

## API Endpoints

### Report Endpoints

#### 1. Report Event
```http
POST /api/report/event/{eventId}
Authorization: Bearer {token}
Content-Type: application/json

{
  "reason": "Inappropriate content",
  "description": "This event contains inappropriate content"
}
```

#### 2. Report Event Manager
```http
POST /api/report/event-manager/{eventManagerId}
Authorization: Bearer {token}
Content-Type: application/json

{
  "reason": "Spam behavior",
  "description": "This event manager is posting spam content"
}
```

#### 3. Report Comment
```http
POST /api/report/comment/{commentId}
Authorization: Bearer {token}
Content-Type: application/json

{
  "reason": "Offensive language",
  "description": "This comment contains offensive language"
}
```

#### 4. Report News
```http
POST /api/report/news/{newsId}
Authorization: Bearer {token}
Content-Type: application/json

{
  "reason": "Fake news",
  "description": "This news article contains false information"
}
```

### Admin Endpoints

#### 5. Get Reports by Target ID
```http
GET /api/report/target/{targetId}?targetType=Event
Authorization: Bearer {adminToken}
```

#### 6. Get All Reports
```http
GET /api/report
Authorization: Bearer {adminToken}
```

#### 7. Update Report Status
```http
PUT /api/report/{reportId}/status
Authorization: Bearer {adminToken}
Content-Type: application/json

"Resolved"
```

### User Endpoints

#### 8. Get My Reports
```http
GET /api/report/my-reports
Authorization: Bearer {token}
```

## Cấu trúc dữ liệu

### Report Entity
```csharp
public class Report
{
    public Guid ReportId { get; set; }
    public string TargetId { get; set; }
    public ReportTargetType TargetType { get; set; }
    public string ReporterId { get; set; }
    public string Reason { get; set; }
    public string? Description { get; set; }
    public ReportStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}
```

### ReportTargetType Enum
```csharp
public enum ReportTargetType
{
    Event = 0,
    Comment = 1,
    Review = 2,
    User = 3,
    Order = 4
}
```

### ReportStatus Enum
```csharp
public enum ReportStatus
{
    Pending = 0,
    Resolved = 1,
    Rejected = 2,
    Other = 3
}
```

## Cấu hình

### MongoDB Settings
```json
{
  "MongoDbSettings": {
    "ConnectionString": "mongodb+srv://...",
    "DatabaseName": "veezy"
  }
}
```

### JWT Settings
```json
{
  "JwtSettings": {
    "Key": "your-secret-key",
    "Issuer": "VeezyIdentityService",
    "Audience": "VeezyClient"
  }
}
```

## Chạy ứng dụng

1. Đảm bảo MongoDB đã được cấu hình
2. Cập nhật connection string trong `appsettings.json`
3. Chạy lệnh:
```bash
dotnet run
```

## Migration từ EventService

Các chức năng report đã được chuyển từ EventService sang FeedbackService:

### Đã xóa khỏi EventService:
- Report endpoints trong NewsController
- Report endpoints trong CommentController
- Report methods trong EventService (nhưng vẫn giữ lại để tương thích ngược)

### Endpoints mới trong FeedbackService:
- `/api/report/event/{eventId}` - Thay thế cho report event
- `/api/report/comment/{commentId}` - Thay thế cho report comment
- `/api/report/news/{newsId}` - Thay thế cho report news
- `/api/report/event-manager/{eventManagerId}` - Mới cho report event manager

## Notification System ✅

### Tích hợp hoàn chỉnh:
- **NotificationService**: Service xử lý gửi thông báo
- **SignalR Hub**: Real-time notification qua WebSocket
- **Admin Notification**: Tự động thông báo cho tất cả admin khi có report mới
- **Database Storage**: Lưu trữ notification trong MongoDB

### Flow hoạt động:
1. User tạo report
2. Report được lưu vào database
3. NotificationService được gọi
4. Tìm tất cả admin accounts
5. Tạo notification cho từng admin
6. Lưu notification vào database
7. Gửi real-time notification qua SignalR

### Notification Content:
- **Title**: "New Report"
- **Message**: "User {reporterName} has reported a {reportType} with ID {targetId}. Reason: {reason}"
- **Redirect URL**: `/reports/{targetId}`
- **Type**: `AdminNewReport`

## Lưu ý

- Tất cả report được lưu trữ trong MongoDB collection "Reports"
- Admin có quyền xem tất cả reports và cập nhật trạng thái
- User chỉ có thể xem reports của mình
- **Notification đã được tích hợp hoàn chỉnh** - Admin sẽ nhận được thông báo real-time khi có report mới
- SignalR hub endpoint: `/notificationHub` 