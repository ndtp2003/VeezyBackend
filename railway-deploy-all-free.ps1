# Railway Deploy All Services - FREE ($5 Credit)
Write-Host "=== Deploy All Veezy Services to Railway (FREE) ===" -ForegroundColor Green

# Check if already logged in
try {
    railway whoami
    Write-Host "✅ Already logged in to Railway" -ForegroundColor Green
} catch {
    Write-Host "🔐 Login to Railway..." -ForegroundColor Yellow
    railway login
}

Write-Host ""
Write-Host "=== Creating and Deploying All Services ===" -ForegroundColor Cyan

# Function to deploy a service
function Deploy-Service {
    param($serviceName, $dockerfilePath)
    
    Write-Host "🚀 Deploying $serviceName..." -ForegroundColor Yellow
    
    # Create service if not exists
    Write-Host "Creating service: $serviceName"
    railway service create $serviceName --no-link 2>$null
    
    # Switch to service
    railway service $serviceName
    
    # Deploy with Dockerfile from root directory
    Write-Host "Deploying with Dockerfile: $dockerfilePath"
    railway up --dockerfile $dockerfilePath
    
    Write-Host "✅ $serviceName deployed!" -ForegroundColor Green
    Write-Host ""
}

# Deploy all services
Write-Host "1️⃣ Gateway (Main Entry Point)..." -ForegroundColor Magenta
Deploy-Service "gateway" "./Gateway/Dockerfile"

Write-Host "2️⃣ Identity Service..." -ForegroundColor Magenta  
Deploy-Service "identity" "./services/IdentityService/IdentityService.API/Dockerfile"

Write-Host "3️⃣ Event Service..." -ForegroundColor Magenta
Deploy-Service "event" "./services/EventService/EventService.API/Dockerfile"

Write-Host "4️⃣ Ticket Service..." -ForegroundColor Magenta
Deploy-Service "ticket" "./services/TicketService/TicketService.API/Dockerfile"

Write-Host "5️⃣ Chat Service..." -ForegroundColor Magenta
Deploy-Service "chat" "./services/ChatService/ChatService.API/Dockerfile"

Write-Host "6️⃣ Analytics Service..." -ForegroundColor Magenta
Deploy-Service "analytics" "./services/AnalyticsService/AnalyticsService.API/Dockerfile"

Write-Host "7️⃣ Notification Service..." -ForegroundColor Magenta
Deploy-Service "notification" "./services/NotificationService/NotificationService.API/Dockerfile"

Write-Host "8️⃣ Feedback Service..." -ForegroundColor Magenta
Deploy-Service "feedback" "./services/FeedbackService/FeedbackService.API/Dockerfile"

Write-Host ""
Write-Host "🎉 ALL SERVICES DEPLOYED! 🎉" -ForegroundColor Green
Write-Host ""
Write-Host "=== Service URLs ===" -ForegroundColor Cyan
Write-Host "Check your dashboard: https://railway.app/dashboard" -ForegroundColor White
Write-Host ""
Write-Host "💰 Cost Estimate: ~$3-4/month (within $5 free credit)" -ForegroundColor Yellow
Write-Host "🕐 Demo Duration: Perfect for 1 month!" -ForegroundColor Green
Write-Host ""
Write-Host "🧪 Test API:" -ForegroundColor Magenta
Write-Host "curl https://[gateway-url]/api/Category" -ForegroundColor White