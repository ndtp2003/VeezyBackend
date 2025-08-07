#!/usr/bin/env pwsh

# Test all domains and generate status report

Write-Host "🧪 TESTING ALL VEEZY DOMAINS & SERVICES..." -ForegroundColor Cyan
Write-Host "=============================================" -ForegroundColor Yellow
Write-Host ""

$domains = @{
    "Gateway API" = "https://api.vezzy.site/api/Category"
    "Identity Subdomain" = "https://identity.vezzy.site/api/Account/test"
    "Event Subdomain" = "https://event.vezzy.site/api/Event"
    "Notification Subdomain" = "https://notification.vezzy.site/api/Notification"
    "Ticket Subdomain" = "https://ticket.vezzy.site/api/Ticket"
    "Analytics Subdomain" = "https://analytics.vezzy.site/api/Analytics"
    "Chat Subdomain" = "https://chat.vezzy.site/api/Chat"
    "Feedback Subdomain" = "https://feedback.vezzy.site/api/Feedback"
}

$localServices = @{
    "Gateway Local" = "http://localhost:5000/api/Category"
    "Identity Local" = "http://localhost:5001/api/Account/test"
    "Notification Local" = "http://localhost:5003/api/Notification"
    "Event Local" = "http://localhost:5004/api/Event"
    "Ticket Local" = "http://localhost:5005/api/Ticket"
    "Analytics Local" = "http://localhost:5006/api/Analytics"
    "Chat Local" = "http://localhost:5007/api/Chat"
    "Feedback Local" = "http://localhost:5008/api/Feedback"
}

function Test-Endpoint {
    param($Name, $Url)
    try {
        $response = Invoke-RestMethod $Url -TimeoutSec 8 -ErrorAction Stop
        Write-Host "✅ $Name - WORKING" -ForegroundColor Green
        return $true
    } catch {
        $errorMsg = $_.Exception.Message
        if ($errorMsg -like "*timeout*") {
            Write-Host "⏳ $Name - TIMEOUT (may be starting)" -ForegroundColor Yellow
        } elseif ($errorMsg -like "*could not be resolved*") {
            Write-Host "🔄 $Name - DNS PROPAGATING" -ForegroundColor Cyan
        } else {
            Write-Host "❌ $Name - ERROR: $errorMsg" -ForegroundColor Red
        }
        return $false
    }
}

# Test public domains
Write-Host "🌐 PUBLIC DOMAINS (via Cloudflare):" -ForegroundColor Magenta
$workingDomains = 0
foreach ($domain in $domains.GetEnumerator()) {
    if (Test-Endpoint $domain.Key $domain.Value) {
        $workingDomains++
    }
}

Write-Host ""

# Test local services
Write-Host "🏠 LOCAL SERVICES:" -ForegroundColor Magenta
$workingLocal = 0
foreach ($service in $localServices.GetEnumerator()) {
    if (Test-Endpoint $service.Key $service.Value) {
        $workingLocal++
    }
}

# Summary
Write-Host ""
Write-Host "📊 SUMMARY:" -ForegroundColor Cyan
Write-Host "   Public Domains: $workingDomains/8 working" -ForegroundColor White
Write-Host "   Local Services: $workingLocal/8 working" -ForegroundColor White

if ($workingLocal -eq 8) {
    Write-Host "   ✅ All local services are ready!" -ForegroundColor Green
} else {
    Write-Host "   ⚠️  Some local services need attention" -ForegroundColor Yellow
}

if ($workingDomains -ge 1) {
    Write-Host "   ✅ Cloudflare Tunnel is working!" -ForegroundColor Green
} else {
    Write-Host "   ❌ Cloudflare Tunnel needs attention" -ForegroundColor Red
}

Write-Host ""
Write-Host "🚀 QUICK ACTIONS:" -ForegroundColor Cyan
Write-Host "   Start everything: .\start-veezy-complete.ps1" -ForegroundColor White
Write-Host "   Quick start: .\quick-start.ps1" -ForegroundColor White
Write-Host "   Check Docker: docker-compose -f docker-compose.production.yml ps" -ForegroundColor White