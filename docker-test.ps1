# Docker Test All Services Script
Write-Host "=== Testing Veezy Docker Services ===" -ForegroundColor Green

$services = @(
    @{Name="Gateway"; Url="http://localhost:5000/api/Category"; HealthUrl="http://localhost:5000"}
    @{Name="IdentityService"; Url="http://localhost:5001/swagger"; HealthUrl="http://localhost:5001"}
    @{Name="NotificationService"; Url="http://localhost:5003/swagger"; HealthUrl="http://localhost:5003"}
    @{Name="EventService"; Url="http://localhost:5004/swagger"; HealthUrl="http://localhost:5004"}
    @{Name="TicketService"; Url="http://localhost:5005/swagger"; HealthUrl="http://localhost:5005"}
    @{Name="AnalyticsService"; Url="http://localhost:5006/swagger"; HealthUrl="http://localhost:5006"}
    @{Name="ChatService"; Url="http://localhost:5007/swagger"; HealthUrl="http://localhost:5007"}
    @{Name="FeedbackService"; Url="http://localhost:5008/swagger"; HealthUrl="http://localhost:5008"}
)

Write-Host "Container Status:" -ForegroundColor Yellow
docker-compose ps

Write-Host ""
Write-Host "Testing Service Endpoints:" -ForegroundColor Yellow

foreach ($service in $services) {
    Write-Host "Testing $($service.Name)..." -ForegroundColor Cyan
    try {
        # Try health endpoint first
        $response = Invoke-WebRequest -Uri $service.HealthUrl -Method GET -TimeoutSec 10 -ErrorAction SilentlyContinue
        if ($response.StatusCode -eq 200) {
            Write-Host "✅ $($service.Name) - Health: OK" -ForegroundColor Green
        } else {
            # Try main URL
            $response = Invoke-WebRequest -Uri $service.Url -Method GET -TimeoutSec 10 -ErrorAction SilentlyContinue
            if ($response.StatusCode -eq 200) {
                Write-Host "✅ $($service.Name) - Service: OK" -ForegroundColor Green
            } else {
                Write-Host "⚠️  $($service.Name) - Status: $($response.StatusCode)" -ForegroundColor Yellow
            }
        }
    } catch {
        Write-Host "❌ $($service.Name) - Error: $($_.Exception.Message)" -ForegroundColor Red
    }
    Start-Sleep -Seconds 1
}

Write-Host ""
Write-Host "=== API Test through Gateway ===" -ForegroundColor Green
try {
    $apiResponse = Invoke-WebRequest -Uri "http://localhost:5000/api/Category" -Method GET -TimeoutSec 15
    if ($apiResponse.StatusCode -eq 200) {
        Write-Host "✅ Gateway API routing - SUCCESS!" -ForegroundColor Green
        Write-Host "Response length: $($apiResponse.Content.Length) bytes" -ForegroundColor Cyan
    } else {
        Write-Host "⚠️  Gateway API - Status: $($apiResponse.StatusCode)" -ForegroundColor Yellow
    }
} catch {
    Write-Host "❌ Gateway API test failed: $($_.Exception.Message)" -ForegroundColor Red
}

Write-Host ""
Write-Host "=== Docker Logs (if needed) ===" -ForegroundColor Yellow
Write-Host "View logs: docker-compose logs [service-name]" -ForegroundColor White
Write-Host "Examples:" -ForegroundColor White
Write-Host "  docker-compose logs gateway" -ForegroundColor Gray
Write-Host "  docker-compose logs identityservice" -ForegroundColor Gray
Write-Host "  docker-compose logs --follow" -ForegroundColor Gray