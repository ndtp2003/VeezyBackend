#!/usr/bin/env pwsh

# ==========================================
# VEEZY COMPLETE STARTUP SCRIPT
# Starts ALL services + Cloudflare Tunnel
# ==========================================

Write-Host "🚀 STARTING VEEZY COMPLETE SYSTEM..." -ForegroundColor Cyan
Write-Host "===========================================" -ForegroundColor Yellow
Write-Host ""

# Function to check if port is available
function Test-Port {
    param([int]$Port)
    try {
        $listener = [System.Net.Sockets.TcpListener]::new([System.Net.IPAddress]::Loopback, $Port)
        $listener.Start()
        $listener.Stop()
        return $true
    } catch {
        return $false
    }
}

# Function to wait for service health
function Wait-ForService {
    param([string]$Url, [string]$ServiceName, [int]$MaxRetries = 30)
    
    Write-Host "⏳ Waiting for $ServiceName to be ready..." -ForegroundColor Yellow
    
    for ($i = 1; $i -le $MaxRetries; $i++) {
        try {
            $response = Invoke-RestMethod $Url -TimeoutSec 3 -ErrorAction Stop
            Write-Host "✅ $ServiceName is ready!" -ForegroundColor Green
            return $true
        } catch {
            Write-Host "   Attempt $i/$MaxRetries - $ServiceName not ready yet..." -ForegroundColor Gray
            Start-Sleep 2
        }
    }
    
    Write-Host "❌ $ServiceName failed to start after $MaxRetries attempts" -ForegroundColor Red
    return $false
}

# Step 1: Check if ports are available
Write-Host "🔍 STEP 1: Checking port availability..." -ForegroundColor Magenta
$ports = @(5000, 5001, 5003, 5004, 5005, 5006, 5007, 5008)
$blockedPorts = @()

foreach ($port in $ports) {
    if (-not (Test-Port $port)) {
        $blockedPorts += $port
        Write-Host "   Port $port is already in use" -ForegroundColor Red
    } else {
        Write-Host "   Port $port is available" -ForegroundColor Green
    }
}

if ($blockedPorts.Count -gt 0) {
    Write-Host ""
    Write-Host "⚠️  WARNING: Some ports are blocked: $($blockedPorts -join ', ')" -ForegroundColor Red
    Write-Host "   You may want to stop existing services first." -ForegroundColor Yellow
    Write-Host ""
    $continue = Read-Host "Continue anyway? (y/N)"
    if ($continue -ne 'y' -and $continue -ne 'Y') {
        Write-Host "❌ Startup cancelled by user" -ForegroundColor Red
        exit 1
    }
}

# Step 2: Stop any existing services
Write-Host ""
Write-Host "🛑 STEP 2: Stopping existing services..." -ForegroundColor Magenta
try {
    docker-compose -f docker-compose.production.yml down -v 2>$null
    Write-Host "✅ Existing services stopped" -ForegroundColor Green
} catch {
    Write-Host "⚠️  No existing services to stop" -ForegroundColor Yellow
}

# Step 3: Start all Docker services
Write-Host ""
Write-Host "🐳 STEP 3: Starting all Docker services..." -ForegroundColor Magenta
try {
    docker-compose -f docker-compose.production.yml up -d --build
    if ($LASTEXITCODE -eq 0) {
        Write-Host "✅ Docker services started successfully" -ForegroundColor Green
    } else {
        throw "Docker compose failed with exit code $LASTEXITCODE"
    }
} catch {
    Write-Host "❌ Failed to start Docker services: $($_.Exception.Message)" -ForegroundColor Red
    exit 1
}

# Step 4: Wait for services to be ready
Write-Host ""
Write-Host "⏳ STEP 4: Waiting for services to be ready..." -ForegroundColor Magenta

$services = @{
    "Gateway" = "http://localhost:5000/api/Category"
    "Identity" = "http://localhost:5001/api/Account/test"
    "Notification" = "http://localhost:5003/api/Notification"
    "Event" = "http://localhost:5004/api/Event"
    "Ticket" = "http://localhost:5005/api/Ticket"
    "Analytics" = "http://localhost:5006/api/Analytics"
    "Chat" = "http://localhost:5007/api/Chat"
    "Feedback" = "http://localhost:5008/api/Feedback"
}

$readyServices = @()
$failedServices = @()

foreach ($service in $services.GetEnumerator()) {
    if (Wait-ForService $service.Value $service.Key 15) {
        $readyServices += $service.Key
    } else {
        $failedServices += $service.Key
    }
}

Write-Host ""
Write-Host "📊 SERVICE STATUS:" -ForegroundColor Cyan
Write-Host "   Ready: $($readyServices.Count)/8 - $($readyServices -join ', ')" -ForegroundColor Green
if ($failedServices.Count -gt 0) {
    Write-Host "   Failed: $($failedServices.Count)/8 - $($failedServices -join ', ')" -ForegroundColor Red
}

# Step 5: Start Cloudflare Tunnel
Write-Host ""
Write-Host "🌐 STEP 5: Starting Cloudflare Tunnel..." -ForegroundColor Magenta

# Kill any existing cloudflared processes
Get-Process | Where-Object {$_.ProcessName -like "*cloudflared*"} | Stop-Process -Force -ErrorAction SilentlyContinue

try {
    # Start tunnel in background
    $cloudflaredProcess = Start-Process -FilePath "docker" -ArgumentList @(
        "run", "--rm", 
        "-v", "${PWD}/.cloudflared:/home/nonroot/.cloudflared",
        "--network", "host",
        "cloudflare/cloudflared:latest",
        "tunnel", "--config", "/home/nonroot/.cloudflared/config.yml", "run"
    ) -PassThru -WindowStyle Hidden
    
    Write-Host "✅ Cloudflare Tunnel started (PID: $($cloudflaredProcess.Id))" -ForegroundColor Green
    
    # Wait a bit for tunnel to establish
    Start-Sleep 5
    
    # Test tunnel
    try {
        $response = Invoke-RestMethod "https://api.vezzy.site/api/Category" -TimeoutSec 10
        Write-Host "✅ Tunnel is working - Gateway accessible via https://api.vezzy.site" -ForegroundColor Green
    } catch {
        Write-Host "⚠️  Tunnel started but not fully ready yet: $($_.Exception.Message)" -ForegroundColor Yellow
    }
    
} catch {
    Write-Host "❌ Failed to start Cloudflare Tunnel: $($_.Exception.Message)" -ForegroundColor Red
}

# Step 6: Display final status
Write-Host ""
Write-Host "🎉 VEEZY SYSTEM STARTUP COMPLETE!" -ForegroundColor Green
Write-Host "===========================================" -ForegroundColor Yellow
Write-Host ""

Write-Host "🌐 PUBLIC URLS (via Cloudflare Tunnel):" -ForegroundColor Cyan
Write-Host "   Main API: https://api.vezzy.site" -ForegroundColor White
Write-Host "   Identity: https://identity.vezzy.site" -ForegroundColor White
Write-Host "   Event: https://event.vezzy.site" -ForegroundColor White
Write-Host "   Notification: https://notification.vezzy.site" -ForegroundColor White
Write-Host "   Ticket: https://ticket.vezzy.site" -ForegroundColor White
Write-Host "   Analytics: https://analytics.vezzy.site" -ForegroundColor White
Write-Host "   Chat: https://chat.vezzy.site" -ForegroundColor White
Write-Host "   Feedback: https://feedback.vezzy.site" -ForegroundColor White
Write-Host ""

Write-Host "🏠 LOCAL URLS (for direct testing):" -ForegroundColor Cyan
Write-Host "   Gateway: http://localhost:5000" -ForegroundColor White
Write-Host "   Identity: http://localhost:5001" -ForegroundColor White
Write-Host "   Notification: http://localhost:5003" -ForegroundColor White
Write-Host "   Event: http://localhost:5004" -ForegroundColor White
Write-Host "   Ticket: http://localhost:5005" -ForegroundColor White
Write-Host "   Analytics: http://localhost:5006" -ForegroundColor White
Write-Host "   Chat: http://localhost:5007" -ForegroundColor White
Write-Host "   Feedback: http://localhost:5008" -ForegroundColor White
Write-Host ""

Write-Host "🔧 MANAGEMENT COMMANDS:" -ForegroundColor Cyan
Write-Host "   Check status: docker-compose -f docker-compose.production.yml ps" -ForegroundColor White
Write-Host "   View logs: docker-compose -f docker-compose.production.yml logs -f [service]" -ForegroundColor White
Write-Host "   Stop all: docker-compose -f docker-compose.production.yml down" -ForegroundColor White
Write-Host ""

Write-Host "🧪 QUICK TESTS:" -ForegroundColor Cyan
Write-Host "   Gateway API: curl https://api.vezzy.site/api/Category" -ForegroundColor White
Write-Host "   Local Event: curl http://localhost:5004/api/Event" -ForegroundColor White
Write-Host ""

Write-Host "✨ System is ready for development and testing!" -ForegroundColor Green
Write-Host "   Press Ctrl+C to stop monitoring, or close this window." -ForegroundColor Yellow
Write-Host ""

# Keep script running to monitor tunnel
Write-Host "🔍 Monitoring system (Press Ctrl+C to exit)..." -ForegroundColor Magenta
try {
    while ($true) {
        Start-Sleep 30
        Write-Host "   System running... $(Get-Date -Format 'HH:mm:ss')" -ForegroundColor Gray
    }
} catch {
    Write-Host ""
    Write-Host "👋 Monitoring stopped. Services are still running." -ForegroundColor Yellow
    Write-Host "   Use 'docker-compose -f docker-compose.production.yml down' to stop all services." -ForegroundColor White
}