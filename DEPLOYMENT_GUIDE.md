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
✅ **Dockerfiles**: Đã tạo Dockerfile cho tất cả services

### 2. Các bước deploy lên Render

#### Bước 1: Chuẩn bị repository
```bash
# Đảm bảo tất cả code đã được commit
git add .
git commit -m "Add Dockerfiles for Render deployment"
git push origin testDeploy
```

#### Bước 2: Deploy từng service trên Render

**Lưu ý quan trọng**: Render không hỗ trợ .NET trực tiếp, nên chúng ta sử dụng **Docker**.

### 3. Deploy Gateway Service

1. **Tạo new Web Service trên Render**
2. **Connect GitHub repository**
3. **Cấu hình**:
   - **Name**: `gateway-veezy`
   - **Language**: `Docker` (không phải .NET)
   - **Root Directory**: `Gateway`
   - **Branch**: `testDeploy`

4. **Environment Variables**:
   ```
   ASPNETCORE_ENVIRONMENT=Production
   PORT=5000
   ```

### 4. Deploy IdentityService

1. **Tạo new Web Service trên Render**
2. **Cấu hình**:
   - **Name**: `identityservice-veezy`
   - **Language**: `Docker`
   - **Root Directory**: `services/IdentityService/IdentityService.API`
   - **Branch**: `testDeploy`

3. **Environment Variables**:
   ```
   ASPNETCORE_ENVIRONMENT=Production
   PORT=5001
   
   # Database Configuration
   MongoDbSettings__ConnectionString=mongodb+srv://phuocndtce171602:ndtp%4009082003@cluster0.ajszsll.mongodb.net/?retryWrites=true&w=majority&appName=Cluster0
   MongoDbSettings__DatabaseName=veezy
   
   # JWT Configuration
   JwtSettings__Secret=thisIsKeyOfVeezyApplicationToPassPermissonAndAuthorizationAndAuthentication
   JwtSettings__Issuer=VeezyIdentityService
   JwtSettings__Audience=VeezyClient
   JwtSettings__AccessTokenExpirationMinutes=180
   JwtSettings__RefreshTokenExpirationDays=7
   
   # Email Configuration
   EmailSettings__SmtpHost=smtp.gmail.com
   EmailSettings__SmtpPort=587
   EmailSettings__SmtpUsername=thanhlpca171336@fpt.edu.vn
   EmailSettings__SmtpPassword=wmhb pcdt lckx bwus
   EmailSettings__FromEmail=thanhlpca171336@fpt.edu.vn
   EmailSettings__FromName=Veezy Website
   
   # Supabase Configuration
   Supabase__ProjectUrl=https://oqijlbtsoeobnditrqxf.supabase.co
   Supabase__ApiKey=eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJpc3MiOiJzdXBhYmFzZSIsInJlZiI6Im9xaWpsYnRzb2VvYm5kaXRycXhmIiwicm9sZSI6InNlcnZpY2Vfcm9sZSIsImlhdCI6MTc0NjE2MjQ2NCwiZXhwIjoyMDYxNzM4NDY0fQ.HDW-Pa_rW0OU_bXujMd97rCEy11QtcGb0lM6SVZkhO0
   ```

### 5. Deploy EventService

1. **Tạo new Web Service trên Render**
2. **Cấu hình**:
   - **Name**: `eventservice-veezy`
   - **Language**: `Docker`
   - **Root Directory**: `services/EventService/EventService.API`
   - **Branch**: `testDeploy`

3. **Environment Variables**:
   ```
   ASPNETCORE_ENVIRONMENT=Production
   PORT=5004
   
   # Database Configuration
   MongoDbSettings__ConnectionString=mongodb+srv://phuocndtce171602:ndtp%4009082003@cluster0.ajszsll.mongodb.net/?retryWrites=true&w=majority&appName=Cluster0
   MongoDbSettings__DatabaseName=veezy
   
   # JWT Configuration
   JwtSettings__Secret=thisIsKeyOfVeezyApplicationToPassPermissonAndAuthorizationAndAuthentication
   JwtSettings__Issuer=VeezyIdentityService
   JwtSettings__Audience=VeezyClient
   JwtSettings__AccessTokenExpirationMinutes=180
   JwtSettings__RefreshTokenExpirationDays=7
   
   # Supabase Configuration
   Supabase__ProjectUrl=https://oqijlbtsoeobnditrqxf.supabase.co
   Supabase__ApiKey=eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJpc3MiOiJzdXBhYmFzZSIsInJlZiI6Im9xaWpsYnRzb2VvYm5kaXRycXhmIiwicm9sZSI6InNlcnZpY2Vfcm9sZSIsImlhdCI6MTc0NjE2MjQ2NCwiZXhwIjoyMDYxNzM4NDY0fQ.HDW-Pa_rW0OU_bXujMd97rCEy11QtcGb0lM6SVZkhO0
   ```

### 6. Deploy TicketService

1. **Tạo new Web Service trên Render**
2. **Cấu hình**:
   - **Name**: `ticketservice-veezy`
   - **Language**: `Docker`
   - **Root Directory**: `services/TicketService/TicketService.API`
   - **Branch**: `testDeploy`

3. **Environment Variables**:
   ```
   ASPNETCORE_ENVIRONMENT=Production
   PORT=5005
   
   # Database Configuration
   MongoDbSettings__ConnectionString=mongodb+srv://phuocndtce171602:ndtp%4009082003@cluster0.ajszsll.mongodb.net/?retryWrites=true&w=majority&appName=Cluster0
   MongoDbSettings__DatabaseName=veezy
   
   # JWT Configuration
   JwtSettings__Secret=thisIsKeyOfVeezyApplicationToPassPermissonAndAuthorizationAndAuthentication
   JwtSettings__Issuer=VeezyIdentityService
   JwtSettings__Audience=VeezyClient
   JwtSettings__AccessTokenExpirationMinutes=180
   JwtSettings__RefreshTokenExpirationDays=7
   
   # Supabase Configuration
   Supabase__ProjectUrl=https://oqijlbtsoeobnditrqxf.supabase.co
   Supabase__ApiKey=eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJpc3MiOiJzdXBhYmFzZSIsInJlZiI6Im9xaWpsYnRzb2VvYm5kaXRycXhmIiwicm9sZSI6InNlcnZpY2Vfcm9sZSIsImlhdCI6MTc0NjE2MjQ2NCwiZXhwIjoyMDYxNzM4NDY0fQ.HDW-Pa_rW0OU_bXujMd97rCEy11QtcGb0lM6SVZkhO0
   ```

### 7. Deploy các Service còn lại

#### NotificationService
- **Name**: `notificationservice-veezy`
- **Language**: `Docker`
- **Root Directory**: `services/NotificationService/NotificationService.API`
- **Environment Variables**: Tương tự như trên, PORT=5003

#### ChatService
- **Name**: `chatservice-veezy`
- **Language**: `Docker`
- **Root Directory**: `services/ChatService/ChatService.API`
- **Environment Variables**: Tương tự như trên, PORT=5007

#### AnalyticsService
- **Name**: `analyticsservice-veezy`
- **Language**: `Docker`
- **Root Directory**: `services/AnalyticsService/AnalyticsService.API`
- **Environment Variables**: Tương tự như trên, PORT=5006

#### FeedbackService
- **Name**: `feedbackservice-veezy`
- **Language**: `Docker`
- **Root Directory**: `services/FeedbackService/FeedbackService.API`
- **Environment Variables**: Tương tự như trên, PORT=5008

### 8. Service URLs sau khi deploy

Sau khi deploy thành công, các service sẽ có URLs như sau:
- Gateway: `https://gateway-veezy.onrender.com`
- IdentityService: `https://identityservice-veezy.onrender.com`
- EventService: `https://eventservice-veezy.onrender.com`
- TicketService: `https://ticketservice-veezy.onrender.com`
- NotificationService: `https://notificationservice-veezy.onrender.com`
- ChatService: `https://chatservice-veezy.onrender.com`
- AnalyticsService: `https://analyticsservice-veezy.onrender.com`
- FeedbackService: `https://feedbackservice-veezy.onrender.com`

### 9. Testing sau khi deploy

1. **Test Gateway**: Truy cập `https://gateway-veezy.onrender.com/swagger`
2. **Test IdentityService**: Truy cập `https://identityservice-veezy.onrender.com/swagger`
3. **Test các service khác**: Tương tự

### 10. Cấu hình Frontend/Mobile

Cập nhật base URL trong frontend và mobile app:
```javascript
// Thay vì localhost
const API_BASE_URL = 'https://gateway-veezy.onrender.com';
```

### 11. Background Jobs (Sau khi deploy thành công)

Các logic cần tự động hóa:
- CleanupOfflineUsers
- Rollback payment/ticket/discount
- EnableWithdrawalForCompletedEventsAsync

Sẽ được implement sau khi deploy thành công và test API hoạt động.

### 12. Troubleshooting

#### Lỗi thường gặp:
1. **Build failed**: Kiểm tra Dockerfile và dependencies
2. **Port binding**: Đảm bảo sử dụng PORT environment variable
3. **CORS errors**: Đã cấu hình AllowAnyOrigin
4. **Database connection**: Kiểm tra MongoDB connection string

#### Logs:
- Kiểm tra logs trong Render dashboard
- Sử dụng `Console.WriteLine()` để debug

### 13. Monitoring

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