# Veezy Backend Deployment Guide

## Tổng quan

Hệ thống Veezy backend bao gồm các microservices sau:
- **Gateway** (Port 5000): API Gateway sử dụng Ocelot
- **IdentityService** (Port 5001): Quản lý authentication, authorization, user management
- **EventService** (Port 5004): Quản lý events, categories, comments
- **TicketService** (Port 5005): Quản lý tickets, orders, payments, funds
- **NotificationService** (Port 5003): Quản lý notifications
- **ChatService** (Port 5007): Real-time chat và AI chat
- **AnalyticsService** (Port 5006): Analytics và reporting
- **FeedbackService** (Port 5008): Feedback và reports

## Cấu hình cho Render Deployment

### 1. Cấu hình đã được cập nhật

✅ **Ocelot Gateway**: Đã cập nhật để sử dụng HTTPS và domain Render
✅ **Program.cs files**: Đã cập nhật để hỗ trợ PORT environment variable
✅ **CORS**: Đã cấu hình để cho phép tất cả origins cho production
✅ **SignalR**: Đã cấu hình WebSocket support

### 2. Các bước deploy lên Render

#### Bước 1: Chuẩn bị repository
```bash
# Đảm bảo tất cả code đã được commit
git add .
git commit -m "Prepare for Render deployment"
git push origin main
```

#### Bước 2: Deploy từng service trên Render

1. **Gateway Service**:
   - Tạo new Web Service trên Render
   - Connect GitHub repository
   - Build Command: `dotnet build Gateway/Gateway.csproj -c Release -o out`
   - Start Command: `dotnet out/Gateway.dll`
   - Environment Variables:
     - `ASPNETCORE_ENVIRONMENT`: Production
     - `PORT`: 5000

2. **IdentityService**:
   - Tạo new Web Service trên Render
   - Connect GitHub repository
   - Build Command: `dotnet build services/IdentityService/IdentityService.API/IdentityService.API.csproj -c Release -o out`
   - Start Command: `dotnet out/IdentityService.API.dll`
   - Environment Variables:
     - `ASPNETCORE_ENVIRONMENT`: Production
     - `PORT`: 5001

3. **EventService**:
   - Tạo new Web Service trên Render
   - Connect GitHub repository
   - Build Command: `dotnet build services/EventService/EventService.API/EventService.API.csproj -c Release -o out`
   - Start Command: `dotnet out/EventService.API.dll`
   - Environment Variables:
     - `ASPNETCORE_ENVIRONMENT`: Production
     - `PORT`: 5004

4. **TicketService**:
   - Tạo new Web Service trên Render
   - Connect GitHub repository
   - Build Command: `dotnet build services/TicketService/TicketService.API/TicketService.API.csproj -c Release -o out`
   - Start Command: `dotnet out/TicketService.API.dll`
   - Environment Variables:
     - `ASPNETCORE_ENVIRONMENT`: Production
     - `PORT`: 5005

5. **NotificationService**:
   - Tạo new Web Service trên Render
   - Connect GitHub repository
   - Build Command: `dotnet build services/NotificationService/NotificationService.API/NotificationService.API.csproj -c Release -o out`
   - Start Command: `dotnet out/NotificationService.API.dll`
   - Environment Variables:
     - `ASPNETCORE_ENVIRONMENT`: Production
     - `PORT`: 5003

6. **ChatService**:
   - Tạo new Web Service trên Render
   - Connect GitHub repository
   - Build Command: `dotnet build services/ChatService/ChatService.API/ChatService.API.csproj -c Release -o out`
   - Start Command: `dotnet out/ChatService.API.dll`
   - Environment Variables:
     - `ASPNETCORE_ENVIRONMENT`: Production
     - `PORT`: 5007

7. **AnalyticsService**:
   - Tạo new Web Service trên Render
   - Connect GitHub repository
   - Build Command: `dotnet build services/AnalyticsService/AnalyticsService.API/AnalyticsService.API.csproj -c Release -o out`
   - Start Command: `dotnet out/AnalyticsService.API.dll`
   - Environment Variables:
     - `ASPNETCORE_ENVIRONMENT`: Production
     - `PORT`: 5006

8. **FeedbackService**:
   - Tạo new Web Service trên Render
   - Connect GitHub repository
   - Build Command: `dotnet build services/FeedbackService/FeedbackService.API/FeedbackService.API.csproj -c Release -o out`
   - Start Command: `dotnet out/FeedbackService.API.dll`
   - Environment Variables:
     - `ASPNETCORE_ENVIRONMENT`: Production
     - `PORT`: 5008

### 3. Cấu hình Environment Variables

Mỗi service cần có các environment variables sau:

#### Database Configuration
```
MongoDbSettings__ConnectionString=mongodb+srv://phuocndtce171602:ndtp%4009082003@cluster0.ajszsll.mongodb.net/?retryWrites=true&w=majority&appName=Cluster0
MongoDbSettings__DatabaseName=veezy
```

#### JWT Configuration
```
JwtSettings__Secret=thisIsKeyOfVeezyApplicationToPassPermissonAndAuthorizationAndAuthentication
JwtSettings__Issuer=VeezyIdentityService
JwtSettings__Audience=VeezyClient
JwtSettings__AccessTokenExpirationMinutes=180
JwtSettings__RefreshTokenExpirationDays=7
```

#### Email Configuration
```
EmailSettings__SmtpHost=smtp.gmail.com
EmailSettings__SmtpPort=587
EmailSettings__SmtpUsername=thanhlpca171336@fpt.edu.vn
EmailSettings__SmtpPassword=wmhb pcdt lckx bwus
EmailSettings__FromEmail=thanhlpca171336@fpt.edu.vn
EmailSettings__FromName=Veezy Website
```

#### Supabase Configuration
```
Supabase__ProjectUrl=https://oqijlbtsoeobnditrqxf.supabase.co
Supabase__ApiKey=eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJpc3MiOiJzdXBhYmFzZSIsInJlZiI6Im9xaWpsYnRzb2VvYm5kaXRycXhmIiwicm9sZSI6InNlcnZpY2Vfcm9sZSIsImlhdCI6MTc0NjE2MjQ2NCwiZXhwIjoyMDYxNzM4NDY0fQ.HDW-Pa_rW0OU_bXujMd97rCEy11QtcGb0lM6SVZkhO0
```

### 4. Service URLs sau khi deploy

Sau khi deploy thành công, các service sẽ có URLs như sau:
- Gateway: `https://gateway-veezy.onrender.com`
- IdentityService: `https://identityservice-veezy.onrender.com`
- EventService: `https://eventservice-veezy.onrender.com`
- TicketService: `https://ticketservice-veezy.onrender.com`
- NotificationService: `https://notificationservice-veezy.onrender.com`
- ChatService: `https://chatservice-veezy.onrender.com`
- AnalyticsService: `https://analyticsservice-veezy.onrender.com`
- FeedbackService: `https://feedbackservice-veezy.onrender.com`

### 5. Testing sau khi deploy

1. **Test Gateway**: Truy cập `https://gateway-veezy.onrender.com/swagger`
2. **Test IdentityService**: Truy cập `https://identityservice-veezy.onrender.com/swagger`
3. **Test các service khác**: Tương tự

### 6. Cấu hình Frontend/Mobile

Cập nhật base URL trong frontend và mobile app:
```javascript
// Thay vì localhost
const API_BASE_URL = 'https://gateway-veezy.onrender.com';
```

### 7. Background Jobs (Sau khi deploy thành công)

Các logic cần tự động hóa:
- CleanupOfflineUsers
- Rollback payment/ticket/discount
- EnableWithdrawalForCompletedEventsAsync

Sẽ được implement sau khi deploy thành công và test API hoạt động.

### 8. Troubleshooting

#### Lỗi thường gặp:
1. **Build failed**: Kiểm tra .NET version (8.0)
2. **Port binding**: Đảm bảo sử dụng PORT environment variable
3. **CORS errors**: Đã cấu hình AllowAnyOrigin
4. **Database connection**: Kiểm tra MongoDB connection string

#### Logs:
- Kiểm tra logs trong Render dashboard
- Sử dụng `Console.WriteLine()` để debug

### 9. Monitoring

- Sử dụng Render dashboard để monitor các service
- Kiểm tra logs thường xuyên
- Monitor performance và errors

## Lưu ý quan trọng

1. **Security**: Đảm bảo các secrets được bảo vệ
2. **Performance**: Monitor resource usage
3. **Backup**: Đảm bảo database được backup
4. **SSL**: Render tự động cung cấp HTTPS
5. **Scaling**: Có thể upgrade plan nếu cần

## Next Steps

Sau khi deploy thành công:
1. Test tất cả APIs
2. Implement background jobs
3. Setup monitoring
4. Configure CI/CD pipeline 