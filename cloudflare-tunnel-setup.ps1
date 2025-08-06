# Cloudflare Tunnel Setup Script for Veezy Backend
Write-Host "=== Cloudflare Tunnel Setup for Veezy ===" -ForegroundColor Green

Write-Host ""
Write-Host "🌐 Prerequisites:" -ForegroundColor Cyan
Write-Host "1. Buy domain (Namecheap, GoDaddy, etc.) - ~$10-15/year" -ForegroundColor Yellow
Write-Host "2. Create Cloudflare account (free)" -ForegroundColor Yellow
Write-Host "3. Add domain to Cloudflare" -ForegroundColor Yellow
Write-Host "4. Change nameservers to Cloudflare" -ForegroundColor Yellow

Write-Host ""
Write-Host "📦 Step 1: Download Cloudflared..." -ForegroundColor Cyan
# Download cloudflared for Windows
if (!(Test-Path "cloudflared.exe")) {
    Write-Host "Downloading cloudflared..." -ForegroundColor Yellow
    Invoke-WebRequest -Uri "https://github.com/cloudflare/cloudflared/releases/latest/download/cloudflared-windows-amd64.exe" -OutFile "cloudflared.exe"
    Write-Host "✅ Downloaded cloudflared.exe" -ForegroundColor Green
}

Write-Host ""
Write-Host "🔐 Step 2: Login to Cloudflare..." -ForegroundColor Cyan
Write-Host "Run this command:" -ForegroundColor White
Write-Host ".\cloudflared.exe tunnel login" -ForegroundColor Yellow

Write-Host ""
Write-Host "🚇 Step 3: Create tunnel..." -ForegroundColor Cyan
Write-Host "Run this command:" -ForegroundColor White
Write-Host ".\cloudflared.exe tunnel create veezy-tunnel" -ForegroundColor Yellow

Write-Host ""
Write-Host "📝 Step 4: Create config file..." -ForegroundColor Cyan
Write-Host "File: config.yml will be created automatically" -ForegroundColor White

Write-Host ""
Write-Host "🌍 Step 5: DNS Setup..." -ForegroundColor Cyan
Write-Host "Run this command (replace YOUR-DOMAIN.com):" -ForegroundColor White
Write-Host ".\cloudflared.exe tunnel route dns veezy-tunnel YOUR-DOMAIN.com" -ForegroundColor Yellow

Write-Host ""
Write-Host "🚀 Step 6: Start tunnel..." -ForegroundColor Cyan
Write-Host "Run this command:" -ForegroundColor White
Write-Host ".\cloudflared.exe tunnel run veezy-tunnel" -ForegroundColor Yellow

Write-Host ""
Write-Host "💡 Important Notes:" -ForegroundColor Magenta
Write-Host "- This script prepares setup only" -ForegroundColor White
Write-Host "- You need to run actual commands manually" -ForegroundColor White
Write-Host "- Keep cloudflared running 24/7" -ForegroundColor White
Write-Host "- All services will be accessible via your domain" -ForegroundColor White

Write-Host ""
Write-Host "📋 After setup, your services will be:" -ForegroundColor Green
Write-Host "https://YOUR-DOMAIN.com           → Gateway (Port 5000)" -ForegroundColor White
Write-Host "https://api.YOUR-DOMAIN.com       → API Endpoints" -ForegroundColor White
Write-Host "https://identity.YOUR-DOMAIN.com  → Identity Service" -ForegroundColor White
Write-Host "https://chat.YOUR-DOMAIN.com      → Chat Service" -ForegroundColor White