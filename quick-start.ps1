#!/usr/bin/env pwsh

# ==========================================
# VEEZY QUICK START SCRIPT
# Simple one-command startup
# ==========================================

Write-Host "🚀 VEEZY QUICK START..." -ForegroundColor Green
Write-Host ""

# Stop existing services
Write-Host "🛑 Stopping existing services..." -ForegroundColor Yellow
docker-compose -f docker-compose.production.yml down 2>$null

# Start all services
Write-Host "🐳 Starting all Docker services..." -ForegroundColor Yellow
docker-compose -f docker-compose.production.yml up -d

# Wait for services
Write-Host "⏳ Waiting for services..." -ForegroundColor Yellow
Start-Sleep 20

# Start Cloudflare Tunnel
Write-Host "🌐 Starting Cloudflare Tunnel..." -ForegroundColor Yellow
Start-Process -FilePath "docker" -ArgumentList @(
    "run", "--rm", 
    "-v", "${PWD}/.cloudflared:/home/nonroot/.cloudflared",
    "--network", "host",
    "cloudflare/cloudflared:latest",
    "tunnel", "--config", "/home/nonroot/.cloudflared/config.yml", "run"
) -WindowStyle Hidden

Start-Sleep 5

# Test
Write-Host "🧪 Testing..." -ForegroundColor Yellow
try {
    $response = Invoke-RestMethod "https://api.vezzy.site/api/Category" -TimeoutSec 10
    Write-Host "✅ SUCCESS! Gateway working at https://api.vezzy.site" -ForegroundColor Green
} catch {
    Write-Host "⚠️  Gateway starting... try again in a moment" -ForegroundColor Yellow
}

Write-Host ""
Write-Host "🎉 READY!" -ForegroundColor Green
Write-Host "   Gateway: https://api.vezzy.site" -ForegroundColor Cyan
Write-Host "   Event: http://localhost:5004" -ForegroundColor Cyan
Write-Host "   All services: localhost:5000-5008" -ForegroundColor Cyan