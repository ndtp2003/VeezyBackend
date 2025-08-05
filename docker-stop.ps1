# Docker Stop All Services Script
Write-Host "=== Stopping Veezy Docker Services ===" -ForegroundColor Yellow

# Stop and remove containers
docker-compose down

Write-Host "✅ All services stopped." -ForegroundColor Green

# Optional: Remove all related images (uncomment if needed)
# Write-Host "Removing Docker images..." -ForegroundColor Yellow
# docker-compose down --rmi all --volumes --remove-orphans

Write-Host ""
Write-Host "To start again: .\docker-start.ps1" -ForegroundColor Cyan