# Railway Deploy Script - Deploy All Services at Once
Write-Host "=== Railway Deployment - Veezy Backend ===" -ForegroundColor Green

# Check if Railway CLI is installed
try {
    railway --version
    Write-Host "✅ Railway CLI found" -ForegroundColor Green
} catch {
    Write-Host "❌ Railway CLI not found. Installing..." -ForegroundColor Yellow
    npm install -g @railway/cli
}

Write-Host ""
Write-Host "=== Railway Deployment Steps ===" -ForegroundColor Cyan

Write-Host "1. 🔐 Login to Railway..." -ForegroundColor Yellow
railway login

Write-Host ""
Write-Host "2. 🚀 Initialize Railway project..." -ForegroundColor Yellow
railway init

Write-Host ""
Write-Host "3. 📦 Deploy all services..." -ForegroundColor Yellow
Write-Host "This will deploy ALL 8 services automatically using docker-compose.yml" -ForegroundColor White
railway up

Write-Host ""
Write-Host "=== Deployment Complete! ===" -ForegroundColor Green
Write-Host "Check your services at: https://railway.app/dashboard" -ForegroundColor Cyan
Write-Host ""
Write-Host "Services will be available at:" -ForegroundColor Yellow
Write-Host "- Gateway: https://[your-project].railway.app" -ForegroundColor White
Write-Host "- Individual services will have their own URLs" -ForegroundColor White
Write-Host ""
Write-Host "💡 Pro tip: Railway automatically handles:" -ForegroundColor Magenta
Write-Host "   ✅ Container networking" -ForegroundColor Green
Write-Host "   ✅ HTTPS certificates" -ForegroundColor Green  
Write-Host "   ✅ Environment variables" -ForegroundColor Green
Write-Host "   ✅ Auto-scaling" -ForegroundColor Green