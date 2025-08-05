# Docker Deployment Guide cho Render

## Tổng quan

Vì Render không hỗ trợ .NET trực tiếp, chúng ta sử dụng Docker để deploy các .NET services.

## Cấu hình đã được chuẩn bị

✅ **Dockerfiles**: Đã tạo cho tất cả 8 services
✅ **.dockerignore**: Đã tạo để tối ưu build
✅ **Program.cs**: Đã cấu hình để hỗ trợ PORT environment variable
✅ **CORS**: Đã cấu hình cho production
✅ **SignalR**: Đã cấu hình WebSocket support

## Các bước deploy trên Render

### 1. Deploy Gateway Service

**Trên Render Dashboard:**

1. **New → Web Service**
2. **Connect GitHub repository**
3. **Cấu hình:**
   - **Name**: `gateway-veezy`
   - **Language**: `Docker` ⚠️ **QUAN TRỌNG**: Chọn Docker, không phải .NET
   - **Root Directory**: `Gateway`
   - **Branch**: `testDeploy`

4. **Environment Variables:**
   ```
   ASPNETCORE_ENVIRONMENT=Production
   PORT=5000
   ```

5. **Click "Create Web Service"**

### 2. Deploy IdentityService

1. **New → Web Service**
2. **Cấu hình:**
   - **Name**: `identityservice-veezy`
   - **Language**: `Docker`
   - **Root Directory**: `services/IdentityService/IdentityService.API`
   - **Branch**: `testDeploy`

3. **Environment Variables:**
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

### 3. Deploy các Service còn lại

#### EventService
- **Name**: `eventservice-veezy`
- **Language**: `Docker`
- **Root Directory**: `services/EventService/EventService.API`
- **Environment Variables**: Tương tự như trên, PORT=5004

#### TicketService
- **Name**: `ticketservice-veezy`
- **Language**: `Docker`
- **Root Directory**: `services/TicketService/TicketService.API`
- **Environment Variables**: Tương tự như trên, PORT=5005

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

## Lưu ý quan trọng

### ⚠️ Cấu hình Render

1. **Language**: Luôn chọn `Docker`, không phải .NET
2. **Root Directory**: Điền chính xác đường dẫn đến thư mục chứa Dockerfile
3. **Environment Variables**: Thêm đầy đủ cho mỗi service
4. **Deploy thứ tự**: Gateway trước, sau đó các service khác

### 🔧 Troubleshooting

#### Lỗi build thường gặp:

1. **"Dockerfile not found"**
   - Kiểm tra Root Directory có đúng không
   - Đảm bảo Dockerfile tồn tại trong thư mục đó

2. **"Build failed"**
   - Kiểm tra logs trong Render dashboard
   - Đảm bảo tất cả dependencies được include trong Dockerfile

3. **"Port binding error"**
   - Đảm bảo PORT environment variable được set
   - Kiểm tra Program.cs có sử dụng PORT variable

4. **"Connection timeout"**
   - Đợi deploy hoàn tất (có thể mất 5-10 phút)
   - Kiểm tra service có start thành công không

### 📊 Monitoring

1. **Logs**: Xem logs trong Render dashboard
2. **Health Check**: Kiểm tra `/swagger` endpoint
3. **Performance**: Monitor resource usage

### 🚀 URLs sau khi deploy

- Gateway: `https://gateway-veezy.onrender.com`
- IdentityService: `https://identityservice-veezy.onrender.com`
- EventService: `https://eventservice-veezy.onrender.com`
- TicketService: `https://ticketservice-veezy.onrender.com`
- NotificationService: `https://notificationservice-veezy.onrender.com`
- ChatService: `https://chatservice-veezy.onrender.com`
- AnalyticsService: `https://analyticsservice-veezy.onrender.com`
- FeedbackService: `https://feedbackservice-veezy.onrender.com`

### 🧪 Testing

1. **Test Gateway**: `https://gateway-veezy.onrender.com/swagger`
2. **Test IdentityService**: `https://identityservice-veezy.onrender.com/swagger`
3. **Test các service khác**: Tương tự

### 📱 Cấu hình Frontend/Mobile

Cập nhật base URL:
```javascript
const API_BASE_URL = 'https://gateway-veezy.onrender.com';
```

## Checklist

- [ ] Deploy Gateway
- [ ] Deploy IdentityService
- [ ] Deploy EventService
- [ ] Deploy TicketService
- [ ] Deploy NotificationService
- [ ] Deploy ChatService
- [ ] Deploy AnalyticsService
- [ ] Deploy FeedbackService
- [ ] Test tất cả APIs
- [ ] Cập nhật frontend/mobile URLs 