# 🚀 Run Cloudflare Tunnel
# Script đơn giản để chạy tunnel

Write-Host "🚀 STARTING CLOUDFLARE TUNNEL" -ForegroundColor Cyan
Write-Host "=============================" -ForegroundColor Cyan

# Kiểm tra thư mục .cloudflared
if (!(Test-Path ".cloudflared")) {
    Write-Host "❌ .cloudflared directory not found!" -ForegroundColor Red
    Write-Host "Please run setup-tunnel-for-others.ps1 first" -ForegroundColor Yellow
    exit 1
}

# Kiểm tra files cần thiết
if (!(Test-Path ".cloudflared/config.yml")) {
    Write-Host "❌ config.yml not found!" -ForegroundColor Red
    exit 1
}

if (!(Test-Path ".cloudflared/bacf7f71-f7d4-4282-bf74-a8a7c16f1cdf.json")) {
    Write-Host "❌ credentials file not found!" -ForegroundColor Red
    exit 1
}

# Kiểm tra Docker services
Write-Host "🔍 Checking Docker services..." -ForegroundColor Yellow
$services = docker-compose -f docker-compose.production.yml ps --format json | ConvertFrom-Json
$runningServices = $services | Where-Object { $_.State -eq "running" }

if ($runningServices.Count -lt 8) {
    Write-Host "⚠️ Some Docker services are not running!" -ForegroundColor Yellow
    Write-Host "Starting services..." -ForegroundColor Yellow
    docker-compose -f docker-compose.production.yml up -d
    Start-Sleep 10
}

Write-Host "✅ Docker services ready" -ForegroundColor Green

# Chạy tunnel
Write-Host "🌐 Starting Cloudflare Tunnel..." -ForegroundColor Yellow
Write-Host "Press Ctrl+C to stop the tunnel" -ForegroundColor Cyan
Write-Host ""

docker run --rm -v ${PWD}/.cloudflared:/home/nonroot/.cloudflared --network host cloudflare/cloudflared:latest tunnel --config /home/nonroot/.cloudflared/config.yml run
