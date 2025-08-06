# Fix All Dockerfiles Script - Remove Gateway dependencies to avoid appsettings.json conflicts
Write-Host "=== Fixing All Dockerfiles ===" -ForegroundColor Green

$services = @(
    "TicketService",
    "AnalyticsService", 
    "NotificationService",
    "ChatService"
)

foreach ($service in $services) {
    $dockerfilePath = "services\$service\$service.API\Dockerfile"
    if (Test-Path $dockerfilePath) {
        Write-Host "Fixing $dockerfilePath..." -ForegroundColor Yellow
        
        # Read content
        $content = Get-Content $dockerfilePath -Raw
        
        # Remove Gateway dependencies and fix COPY commands
        $content = $content -replace 'COPY \["Gateway/Gateway\.csproj", "Gateway/"\]', ''
        $content = $content -replace 'COPY \. \.', "# Copy only necessary source files`nCOPY [`"services/$service/`", `"services/$service/`"]`nCOPY [`"building-blocks/`", `"building-blocks/`"]"
        
        # Handle specific service dependencies
        if ($service -eq "TicketService") {
            $content = $content -replace '# Copy only necessary source files', "# Copy only necessary source files`nCOPY [`"services/IdentityService/`", `"services/IdentityService/`"]`nCOPY [`"services/NotificationService/`", `"services/NotificationService/`"]"
        }
        elseif ($service -eq "AnalyticsService") {
            $content = $content -replace '# Copy only necessary source files', "# Copy only necessary source files`nCOPY [`"services/IdentityService/`", `"services/IdentityService/`"]"
        }
        elseif ($service -eq "NotificationService") {
            $content = $content -replace '# Copy only necessary source files', "# Copy only necessary source files`nCOPY [`"services/IdentityService/`", `"services/IdentityService/`"]"
        }
        
        # Write back
        $content | Set-Content $dockerfilePath -Encoding UTF8
        Write-Host "✅ Fixed $dockerfilePath" -ForegroundColor Green
    }
}

Write-Host ""
Write-Host "✅ All Dockerfiles fixed!" -ForegroundColor Green
Write-Host "Now run: .\docker-build.ps1" -ForegroundColor Cyan
