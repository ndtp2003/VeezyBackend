# Test All Services Script
Write-Host "=== Testing All Veezy Services ===" -ForegroundColor Green

$services = @(
    @{Name="Gateway (HTTP)"; Url="http://localhost:5000/api/Event/home?onlyUpcoming=false"}
    @{Name="Gateway (HTTPS)"; Url="https://localhost:5443/api/Event/home?onlyUpcoming=false"}
    @{Name="IdentityService"; Url="http://localhost:5001/swagger"}
    @{Name="NotificationService"; Url="http://localhost:5003/swagger"}
    @{Name="EventService"; Url="http://localhost:5004/swagger"}
    @{Name="TicketService"; Url="http://localhost:5005/swagger"}
    @{Name="AnalyticsService"; Url="http://localhost:5006/swagger"}
    @{Name="ChatService"; Url="http://localhost:5007/swagger"}
    @{Name="FeedbackService"; Url="http://localhost:5008/swagger"}
)

foreach ($service in $services) {
    Write-Host "Testing $($service.Name)..." -ForegroundColor Yellow
    try {
        $response = Invoke-WebRequest -Uri $service.Url -Method GET -TimeoutSec 10 -ErrorAction Stop
        Write-Host "✅ $($service.Name) - Status: $($response.StatusCode)" -ForegroundColor Green
    } catch {
        Write-Host "❌ $($service.Name) - Error: $($_.Exception.Message)" -ForegroundColor Red
    }
    Start-Sleep -Seconds 1
}

Write-Host ""
Write-Host "=== Test Complete ===" -ForegroundColor Green