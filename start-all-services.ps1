# Start All Veezy Services Script
Write-Host "=== Starting All Veezy Services ===" -ForegroundColor Green

# Array of services to start
$services = @(
    @{Name="Gateway"; Path="Gateway"; Port="5000"}
    @{Name="IdentityService"; Path="services/IdentityService/IdentityService.API"; Port="5001"}
    @{Name="NotificationService"; Path="services/NotificationService/NotificationService.API"; Port="5003"}
    @{Name="EventService"; Path="services/EventService/EventService.API"; Port="5004"}
    @{Name="TicketService"; Path="services/TicketService/TicketService.API"; Port="5005"}
    @{Name="AnalyticsService"; Path="services/AnalyticsService/AnalyticsService.API"; Port="5006"}
    @{Name="ChatService"; Path="services/ChatService/ChatService.API"; Port="5007"}
    @{Name="FeedbackService"; Path="services/FeedbackService/FeedbackService.API"; Port="5008"}
)

# Start each service in background
foreach ($service in $services) {
    Write-Host "Starting $($service.Name) on port $($service.Port)..." -ForegroundColor Yellow
    
    # Start service in new PowerShell window
    $command = "cd '$($service.Path)'; dotnet run --environment=Development"
    Start-Process powershell -ArgumentList "-NoExit", "-Command", $command -WindowStyle Normal
    
    Start-Sleep -Seconds 2
}

Write-Host "" 
Write-Host "=== All Services Started! ===" -ForegroundColor Green
Write-Host "Gateway (HTTP):    http://localhost:5000" -ForegroundColor Cyan
Write-Host "Gateway (HTTPS):   https://localhost:5443" -ForegroundColor Cyan
Write-Host "IdentityService:   http://localhost:5001/swagger" -ForegroundColor Cyan  
Write-Host "NotificationSvc:   http://localhost:5003/swagger" -ForegroundColor Cyan
Write-Host "EventService:      http://localhost:5004/swagger" -ForegroundColor Cyan
Write-Host "TicketService:     http://localhost:5005/swagger" -ForegroundColor Cyan
Write-Host "AnalyticsService:  http://localhost:5006/swagger" -ForegroundColor Cyan
Write-Host "ChatService:       http://localhost:5007/swagger" -ForegroundColor Cyan
Write-Host "FeedbackService:   http://localhost:5008/swagger" -ForegroundColor Cyan
Write-Host ""
Write-Host "Wait 30-60 seconds for all services to fully start before testing API calls." -ForegroundColor Yellow
Write-Host "Press any key to check service status..." -ForegroundColor Magenta
$null = $Host.UI.RawUI.ReadKey("NoEcho,IncludeKeyDown")

# Check service status
Write-Host ""
Write-Host "=== Checking Service Status ===" -ForegroundColor Green
foreach ($service in $services) {
    try {
        $response = Invoke-WebRequest -Uri "http://localhost:$($service.Port)/health" -Method GET -TimeoutSec 5 -ErrorAction SilentlyContinue
        if ($response.StatusCode -eq 200) {
            Write-Host "✅ $($service.Name) - OK" -ForegroundColor Green
        } else {
            Write-Host "⚠️  $($service.Name) - Status: $($response.StatusCode)" -ForegroundColor Yellow
        }
    } catch {
        # Try swagger endpoint instead
        try {
            $response = Invoke-WebRequest -Uri "http://localhost:$($service.Port)/swagger" -Method GET -TimeoutSec 5 -ErrorAction SilentlyContinue
            if ($response.StatusCode -eq 200) {
                Write-Host "✅ $($service.Name) - OK (swagger)" -ForegroundColor Green
            } else {
                Write-Host "❌ $($service.Name) - Not responding" -ForegroundColor Red
            }
        } catch {
            Write-Host "❌ $($service.Name) - Not responding" -ForegroundColor Red
        }
    }
}

Write-Host ""
Write-Host "=== Ready to test! ===" -ForegroundColor Green
Write-Host "Try HTTP:  http://localhost:5000/api/Event/home?onlyUpcoming=false&sortBy=StartAt&sortDescending=false" -ForegroundColor Cyan
Write-Host "Try HTTPS: https://localhost:5443/api/Event/home?onlyUpcoming=false&sortBy=StartAt&sortDescending=false" -ForegroundColor Green