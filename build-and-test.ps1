# Build and Test Script for Veezy Backend
Write-Host "=== Veezy Backend Build and Test Script ===" -ForegroundColor Green

# Function to check if command exists
function Test-CommandExists {
    param($command)
    $null = Get-Command $command -ErrorAction SilentlyContinue
    return $?
}

# Check prerequisites
Write-Host "Checking prerequisites..." -ForegroundColor Yellow

if (-not (Test-CommandExists "dotnet")) {
    Write-Error ".NET SDK is not installed or not in PATH"
    exit 1
}

if (-not (Test-CommandExists "docker")) {
    Write-Error "Docker is not installed or not in PATH"
    exit 1
}

Write-Host "Prerequisites check passed!" -ForegroundColor Green

# Clean previous builds
Write-Host "Cleaning previous builds..." -ForegroundColor Yellow
dotnet clean VeezyBackend.sln

# Restore NuGet packages
Write-Host "Restoring NuGet packages..." -ForegroundColor Yellow
dotnet restore VeezyBackend.sln

if ($LASTEXITCODE -ne 0) {
    Write-Error "NuGet restore failed"
    exit 1
}

# Build the solution
Write-Host "Building solution..." -ForegroundColor Yellow
dotnet build VeezyBackend.sln --configuration Release --no-restore

if ($LASTEXITCODE -ne 0) {
    Write-Error "Build failed"
    exit 1
}

Write-Host "Solution build completed successfully!" -ForegroundColor Green

# Test Docker builds
Write-Host "Testing Docker builds..." -ForegroundColor Yellow

$services = @(
    "Gateway",
    "services/IdentityService/IdentityService.API",
    "services/EventService/EventService.API",
    "services/TicketService/TicketService.API",
    "services/ChatService/ChatService.API",
    "services/AnalyticsService/AnalyticsService.API",
    "services/NotificationService/NotificationService.API",
    "services/FeedbackService/FeedbackService.API"
)

foreach ($service in $services) {
    $serviceName = Split-Path $service -Leaf
    Write-Host "Testing Docker build for $serviceName..." -ForegroundColor Yellow
    
    docker build -t "veezy-$serviceName" -f "$service/Dockerfile" .
    
    if ($LASTEXITCODE -ne 0) {
        Write-Error "Docker build failed for $serviceName"
        exit 1
    }
    
    Write-Host "Docker build successful for $serviceName" -ForegroundColor Green
}

Write-Host "All Docker builds completed successfully!" -ForegroundColor Green

# Test docker-compose
Write-Host "Testing docker-compose configuration..." -ForegroundColor Yellow
docker-compose config

if ($LASTEXITCODE -ne 0) {
    Write-Error "Docker-compose configuration validation failed"
    exit 1
}

Write-Host "Docker-compose configuration is valid!" -ForegroundColor Green

Write-Host "=== Build and Test Completed Successfully! ===" -ForegroundColor Green
Write-Host ""
Write-Host "Next steps:" -ForegroundColor Cyan
Write-Host "1. Run 'docker-compose up -d' to start all services" -ForegroundColor White
Write-Host "2. Access Gateway at http://localhost:5000" -ForegroundColor White
Write-Host "3. Check individual services:" -ForegroundColor White
Write-Host "   - IdentityService: http://localhost:5001" -ForegroundColor White
Write-Host "   - EventService: http://localhost:5004" -ForegroundColor White
Write-Host "   - TicketService: http://localhost:5005" -ForegroundColor White
Write-Host "   - ChatService: http://localhost:5007" -ForegroundColor White
Write-Host "   - AnalyticsService: http://localhost:5006" -ForegroundColor White
Write-Host "   - NotificationService: http://localhost:5003" -ForegroundColor White
Write-Host "   - FeedbackService: http://localhost:5008" -ForegroundColor White