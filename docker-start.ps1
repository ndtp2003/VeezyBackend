# Docker Start All Services Script
Write-Host "=== Starting Veezy Docker Services ===" -ForegroundColor Green

# Start all services
Write-Host "Starting services with Docker Compose..." -ForegroundColor Yellow
docker-compose up -d

if ($LASTEXITCODE -eq 0) {
    Write-Host "✅ Services started successfully!" -ForegroundColor Green
    
    Write-Host ""
    Write-Host "=== Container Status ===" -ForegroundColor Cyan
    docker-compose ps
    
    Write-Host ""
    Write-Host "=== Service URLs ===" -ForegroundColor Green
    Write-Host "Gateway:           http://localhost:5000" -ForegroundColor Cyan
    Write-Host "IdentityService:   http://localhost:5001/swagger" -ForegroundColor Cyan
    Write-Host "NotificationSvc:   http://localhost:5003/swagger" -ForegroundColor Cyan
    Write-Host "EventService:      http://localhost:5004/swagger" -ForegroundColor Cyan
    Write-Host "TicketService:     http://localhost:5005/swagger" -ForegroundColor Cyan
    Write-Host "AnalyticsService:  http://localhost:5006/swagger" -ForegroundColor Cyan
    Write-Host "ChatService:       http://localhost:5007/swagger" -ForegroundColor Cyan
    Write-Host "FeedbackService:   http://localhost:5008/swagger" -ForegroundColor Cyan
    
    Write-Host ""
    Write-Host "Wait 60-120 seconds for all services to fully start..." -ForegroundColor Yellow
    Write-Host "Then run: .\docker-test.ps1" -ForegroundColor Magenta
    
} else {
    Write-Host "❌ Failed to start services!" -ForegroundColor Red
    Write-Host "Check logs with: docker-compose logs" -ForegroundColor Yellow
}