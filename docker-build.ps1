# Docker Build All Services Script
Write-Host "=== Building Veezy Docker Images ===" -ForegroundColor Green

# Stop any running containers first
Write-Host "Stopping existing containers..." -ForegroundColor Yellow
docker-compose down --remove-orphans 2>$null

# Clean up unused images (optional)
Write-Host "Cleaning up old images..." -ForegroundColor Yellow
docker system prune -f

# Build all services
Write-Host "Building all services..." -ForegroundColor Green
docker-compose build --no-cache --parallel

if ($LASTEXITCODE -eq 0) {
    Write-Host "✅ Build successful!" -ForegroundColor Green
    Write-Host ""
    Write-Host "Next steps:" -ForegroundColor Cyan
    Write-Host "1. Run: .\docker-start.ps1" -ForegroundColor White
    Write-Host "2. Wait for services to start" -ForegroundColor White
    Write-Host "3. Test: .\docker-test.ps1" -ForegroundColor White
} else {
    Write-Host "❌ Build failed!" -ForegroundColor Red
    Write-Host "Check the error messages above." -ForegroundColor Yellow
}

# Show images
Write-Host ""
Write-Host "Docker images:" -ForegroundColor Yellow
docker images | findstr veezy