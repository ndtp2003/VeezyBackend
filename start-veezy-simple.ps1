#!/usr/bin/env pwsh

Write-Host "🚀 Starting Veezy Complete System..." -ForegroundColor Green
Write-Host ""

# Stop any running containers first
Write-Host "🧹 Cleaning up existing containers..." -ForegroundColor Yellow
docker-compose -f docker-compose.production.yml down 2>$null

# Start all services
Write-Host "🐳 Starting all Docker services..." -ForegroundColor Cyan
docker-compose -f docker-compose.production.yml up -d

# Wait for services to start
Write-Host "⏳ Waiting for services to initialize..." -ForegroundColor Yellow
Start-Sleep 15

# Check if services are running
Write-Host "🔍 Checking service status..." -ForegroundColor Cyan
$services = docker-compose -f docker-compose.production.yml ps --format "table {{.Name}}\t{{.Status}}"
Write-Host $services

# Start Cloudflare Tunnel
Write-Host ""
Write-Host "🌐 Starting Cloudflare Tunnel..." -ForegroundColor Magenta
Write-Host "📝 Services will be available at:" -ForegroundColor White
Write-Host "   🌍 Public API: https://api.vezzy.site" -ForegroundColor Green
Write-Host "   🏠 Local API:  http://localhost:5000" -ForegroundColor Green
Write-Host ""

# Run tunnel (blocking)
docker run --rm -v ${PWD}/.cloudflared:/home/nonroot/.cloudflared --network host cloudflare/cloudflared:latest tunnel --config /home/nonroot/.cloudflared/config.yml run