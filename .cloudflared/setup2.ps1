# 🌐 Setup Cloudflare Tunnel for Others
# Chạy script này để setup tunnel trên máy khác

Write-Host "🌐 SETUP CLOUDFLARE TUNNEL FOR OTHERS" -ForegroundColor Cyan
Write-Host "=====================================" -ForegroundColor Cyan

# Kiểm tra Docker
Write-Host "🔍 Checking Docker..." -ForegroundColor Yellow
try {
    docker --version | Out-Null
    Write-Host "✅ Docker is available" -ForegroundColor Green
} catch {
    Write-Host "❌ Docker not found. Please install Docker Desktop first." -ForegroundColor Red
    exit 1
}

# Tạo thư mục .cloudflared
Write-Host "📁 Creating .cloudflared directory..." -ForegroundColor Yellow
if (!(Test-Path ".cloudflared")) {
    New-Item -ItemType Directory -Path ".cloudflared" | Out-Null
    Write-Host "✅ Created .cloudflared directory" -ForegroundColor Green
} else {
    Write-Host "✅ .cloudflared directory already exists" -ForegroundColor Green
}

# Tạo config.yml
Write-Host "📝 Creating config.yml..." -ForegroundColor Yellow
$configContent = @"
tunnel: bacf7f71-f7d4-4282-bf74-a8a7c16f1cdf
credentials-file: /home/nonroot/.cloudflared/bacf7f71-f7d4-4282-bf74-a8a7c16f1cdf.json

ingress:
  # Main API Gateway - All APIs via Gateway
  - hostname: api.vezzy.site
    service: http://host.docker.internal:5000
    
  # Individual Microservices - Direct Access
  - hostname: identity.vezzy.site
    service: http://host.docker.internal:5001
    
  - hostname: event.vezzy.site
    service: http://host.docker.internal:5004
    
  - hostname: notification.vezzy.site
    service: http://host.docker.internal:5003
    
  - hostname: ticket.vezzy.site
    service: http://host.docker.internal:5005
    
  - hostname: analytics.vezzy.site
    service: http://host.docker.internal:5006
    
  - hostname: chat.vezzy.site
    service: http://host.docker.internal:5007
    
  - hostname: feedback.vezzy.site
    service: http://host.docker.internal:5008
    
  # Frontend - Temporary placeholder until frontend deployed
  - hostname: vezzy.site
    service: http_status:200
    
  - hostname: www.vezzy.site
    service: http_status:200
    
  # Default catch-all
  - service: http_status:404
"@

$configContent | Out-File -FilePath ".cloudflared/config.yml" -Encoding UTF8
Write-Host "✅ Created config.yml" -ForegroundColor Green

# Tạo credentials file
Write-Host "🔐 Creating credentials file..." -ForegroundColor Yellow
$credentialsContent = '{"AccountTag":"89ef8acbfaea9c89f70aecefdee4d6ab","TunnelSecret":"4O5/IRI7Wah0Gu3NZuYOMwXQfeFdltiFFHmE2irpUes=","TunnelID":"bacf7f71-f7d4-4282-bf74-a8a7c16f1cdf","Endpoint":""}'
$credentialsContent | Out-File -FilePath ".cloudflared/bacf7f71-f7d4-4282-bf74-a8a7c16f1cdf.json" -Encoding UTF8
Write-Host "✅ Created credentials file" -ForegroundColor Green

# Build và start Docker services
Write-Host "🐳 Building and starting Docker services..." -ForegroundColor Yellow
Write-Host "⏳ This may take a few minutes..." -ForegroundColor Yellow

docker-compose -f docker-compose.production.yml down 2>$null
docker-compose -f docker-compose.production.yml build --no-cache
docker-compose -f docker-compose.production.yml up -d

Write-Host "✅ Docker services started" -ForegroundColor Green

# Chờ services khởi động
Write-Host "⏳ Waiting for services to start..." -ForegroundColor Yellow
Start-Sleep 30

# Test local services
Write-Host "🧪 Testing local services..." -ForegroundColor Yellow
try {
    $response = Invoke-WebRequest -Uri "http://localhost:5000/api/Category" -UseBasicParsing -TimeoutSec 10
    if ($response.StatusCode -eq 200) {
        Write-Host "✅ Local Gateway working" -ForegroundColor Green
    } else {
        Write-Host "⚠️ Local Gateway returned status: $($response.StatusCode)" -ForegroundColor Yellow
    }
} catch {
    Write-Host "❌ Local Gateway test failed: $($_.Exception.Message)" -ForegroundColor Red
}

# Hướng dẫn chạy tunnel
Write-Host ""
Write-Host "🚀 SETUP COMPLETE!" -ForegroundColor Green
Write-Host "==================" -ForegroundColor Green
Write-Host ""
Write-Host "📋 Next steps:" -ForegroundColor Cyan
Write-Host "1. Run this command to start Cloudflare Tunnel:" -ForegroundColor White
Write-Host "   docker run --rm -v ${PWD}/.cloudflared:/home/nonroot/.cloudflared --network host cloudflare/cloudflared:latest tunnel --config /home/nonroot/.cloudflared/config.yml run" -ForegroundColor Yellow
Write-Host ""
Write-Host "2. Test the tunnel:" -ForegroundColor White
Write-Host "   curl https://api.vezzy.site/api/Category" -ForegroundColor Yellow
Write-Host ""
Write-Host "3. To stop everything:" -ForegroundColor White
Write-Host "   docker-compose -f docker-compose.production.yml down" -ForegroundColor Yellow
Write-Host ""
Write-Host "⚠️ IMPORTANT: Only one person can run the tunnel at a time!" -ForegroundColor Red
Write-Host "   Make sure to stop the tunnel on other machines first." -ForegroundColor Red
