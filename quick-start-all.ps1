# ==================================================
# VEEZY BACKEND - QUICK START SCRIPT (Clean Version)
# ==================================================
# This script quickly starts all services without prompts
# Perfect for development automation
# UPDATED: Emoji-free for cross-platform compatibility

Write-Host "[QUICK-START] Starting Veezy Backend Services..." -ForegroundColor Cyan

$services = @(
    @{ Name = "IdentityService"; Path = "..\VeezyBackend\services\IdentityService\IdentityService.API"; Port = 5001 },
    @{ Name = "NotificationService"; Path = "..\VeezyBackend\services\NotificationService\NotificationService.API"; Port = 5003 },
    @{ Name = "EventService"; Path = "..\VeezyBackend\services\EventService\EventService.API"; Port = 5004 },
    @{ Name = "TicketService"; Path = "..\VeezyBackend\services\TicketService\TicketService.API"; Port = 5005 },
    @{ Name = "AnalyticsService"; Path = "..\VeezyBackend\services\AnalyticsService\AnalyticsService.API"; Port = 5006 },
    @{ Name = "ChatService"; Path = "..\VeezyBackend\services\ChatService\ChatService.API"; Port = 5007 },
    @{ Name = "FeedbackService"; Path = "..\VeezyBackend\services\FeedbackService\FeedbackService.API"; Port = 5008 },
    @{ Name = "Gateway"; Path = "..\VeezyBackend\Gateway"; Port = 5000 }
)

$successCount = 0

foreach ($service in $services) {
    $fullPath = Join-Path $PWD $service.Path
    if (Test-Path $fullPath) {
        Write-Host "[STARTING] $($service.Name) on port $($service.Port)..." -ForegroundColor Yellow
        
        $arguments = @(
            "-NoExit",
            "-Command",
            "cd '$fullPath'; Write-Host '[SERVICE] Starting $($service.Name) on port $($service.Port)' -ForegroundColor Green; dotnet run"
        )
        
        Start-Process "powershell.exe" -ArgumentList $arguments -WindowStyle Normal
        $successCount++
        Start-Sleep -Seconds 2
    } else {
        Write-Host "[ERROR] Path not found: $fullPath" -ForegroundColor Red
    }
}

Write-Host "[SUCCESS] Started $successCount/$($services.Count) services!" -ForegroundColor Green
Write-Host "[INFO] Gateway: http://localhost:5000" -ForegroundColor Cyan
Write-Host "[INFO] Gateway Swagger: http://localhost:5000/swagger" -ForegroundColor Cyan
Write-Host ""
Write-Host "[NOTE] All services are starting in parallel." -ForegroundColor Yellow
Write-Host "[NOTE] Use 'start-services-sequential.ps1' for sequential startup with health checks." -ForegroundColor Yellow
Write-Host "[NOTE] Use 'check-services-status-clean.ps1' to verify all services are healthy." -ForegroundColor Yellow
Write-Host "[NOTE] Use 'stop-all-services.ps1' to stop all services." -ForegroundColor Yellow
