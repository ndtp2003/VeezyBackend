# Script to check and synchronize package versions across all projects

Write-Host "Checking package versions across all projects..." -ForegroundColor Green

# Define common packages that should have consistent versions
$commonPackages = @{
    "BCrypt.Net-Next" = "4.0.3"
    "Microsoft.AspNetCore.Authentication.JwtBearer" = "8.0.15"
    "Microsoft.AspNetCore.OpenApi" = "8.0.15"
    "Microsoft.Extensions.Options" = "8.0.2"
    "QRCoder" = "1.6.0"
    "Swashbuckle.AspNetCore" = "8.1.1"
    "System.Drawing.Common" = "8.0.16"
    "System.IdentityModel.Tokens.Jwt" = "8.9.0"
    "ZXing.Net.Bindings.Windows.Compatibility" = "0.16.13"
    "MongoDB.Driver" = "3.4.0"
    "MongoDB.Driver.Core" = "2.30.0"
    "AutoMapper" = "12.0.1"
    "AutoMapper.Extensions.Microsoft.DependencyInjection" = "12.0.1"
    "ClosedXML" = "0.105.0"
    "Microsoft.AspNetCore.SignalR" = "1.1.0"
    "Ocelot" = "22.0.1"
}

# Get all .csproj files
$csprojFiles = Get-ChildItem -Recurse -Filter "*.csproj" | Where-Object { $_.FullName -notlike "*obj*" -and $_.FullName -notlike "*bin*" }

Write-Host "Found $($csprojFiles.Count) project files" -ForegroundColor Yellow

foreach ($csprojFile in $csprojFiles) {
    Write-Host "`nChecking: $($csprojFile.Name)" -ForegroundColor Cyan
    
    $content = Get-Content $csprojFile.FullName -Raw
    
    # Check each common package
    foreach ($package in $commonPackages.GetEnumerator()) {
        $packageName = $package.Key
        $expectedVersion = $package.Value
        
        # Find package reference
        $pattern = "Include=`"$packageName`".*Version=`"([^`"]*)`""
        if ($content -match $pattern) {
            $currentVersion = $matches[1]
            if ($currentVersion -ne $expectedVersion) {
                Write-Host "  X $packageName`: $currentVersion (should be $expectedVersion)" -ForegroundColor Red
            } else {
                Write-Host "  OK $packageName`: $currentVersion" -ForegroundColor Green
            }
        } else {
            Write-Host "  ? $packageName`: Not found" -ForegroundColor Yellow
        }
    }
}

Write-Host "`nPackage version check completed!" -ForegroundColor Green
Write-Host "If there are version mismatches, consider updating them to the latest versions." -ForegroundColor Yellow 