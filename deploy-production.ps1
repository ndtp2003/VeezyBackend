#!/usr/bin/env pwsh

Write-Host "🚀 Starting Veezy Production Deployment to vezzy.site..." -ForegroundColor Green

# Stop existing services
Write-Host "📋 Stopping existing services..." -ForegroundColor Yellow
docker-compose -f docker-compose.production.yml down

# Build all services
Write-Host "🏗️ Building all services..." -ForegroundColor Yellow
docker-compose -f docker-compose.production.yml build

# Start services
Write-Host "🌟 Starting production services..." -ForegroundColor Yellow
docker-compose -f docker-compose.production.yml up -d

# Wait for services to be ready
Write-Host "⏳ Waiting for services to start..." -ForegroundColor Yellow
Start-Sleep 30

# Check service status
Write-Host "🔍 Checking service status..." -ForegroundColor Yellow
docker-compose -f docker-compose.production.yml ps

Write-Host ""
Write-Host "✅ Production deployment completed!" -ForegroundColor Green
Write-Host ""
Write-Host "🌐 Your Veezy application is now available at:" -ForegroundColor Cyan
Write-Host "   • Main site: https://vezzy.site" -ForegroundColor White
Write-Host "   • API: https://api.vezzy.site" -ForegroundColor White
Write-Host "   • WWW: https://www.vezzy.site" -ForegroundColor White
Write-Host ""
Write-Host "📊 Monitor your services:" -ForegroundColor Cyan
Write-Host "   • docker-compose -f docker-compose.production.yml logs -f" -ForegroundColor White
Write-Host "   • docker-compose -f docker-compose.production.yml ps" -ForegroundColor White
Write-Host ""
Write-Host "🔧 To stop services:" -ForegroundColor Cyan
Write-Host "   • docker-compose -f docker-compose.production.yml down" -ForegroundColor White