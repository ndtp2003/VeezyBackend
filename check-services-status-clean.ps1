# ============================================
# Veezy Backend Service Status Checker (Clean)
# ============================================

# Color functions
function Write-ColorOutput($ForegroundColor) {
    $fc = $host.UI.RawUI.ForegroundColor
    $host.UI.RawUI.ForegroundColor = $ForegroundColor
    if ($args) {
        Write-Output $args
    }
    else {
        $input | Write-Output
    }
    $host.UI.RawUI.ForegroundColor = $fc
}

function Write-Success { Write-ColorOutput Green $args }
function Write-Error { Write-ColorOutput Red $args }
function Write-Warning { Write-ColorOutput Yellow $args }
function Write-Info { Write-ColorOutput Cyan $args }
function Write-Header { Write-ColorOutput Magenta $args }

# Service definitions
$services = @(
    @{ Name = "API Gateway"; Port = 5000; Url = "http://localhost:5000" },
    @{ Name = "Identity Service"; Port = 5001; Url = "http://localhost:5001" },
    @{ Name = "Notification Service"; Port = 5003; Url = "http://localhost:5003" },
    @{ Name = "Event Service"; Port = 5004; Url = "http://localhost:5004" },
    @{ Name = "Ticket Service"; Port = 5005; Url = "http://localhost:5005" },
    @{ Name = "Analytics Service"; Port = 5006; Url = "http://localhost:5006" },
    @{ Name = "Chat Service"; Port = 5007; Url = "http://localhost:5007" },
    @{ Name = "Feedback Service"; Port = 5008; Url = "http://localhost:5008" }
)

# Function to check if port is in use
function Test-PortInUse {
    param([int]$Port)
    try {
        $connection = Get-NetTCPConnection -LocalPort $Port -ErrorAction Stop
        return $true
    }
    catch {
        return $false
    }
}

# Function to test HTTP endpoint
function Test-HttpEndpoint {
    param([string]$Url)
    try {
        $response = Invoke-WebRequest -Uri $Url -Method GET -TimeoutSec 5 -ErrorAction Stop
        return $response.StatusCode -eq 200
    }
    catch {
        return $false
    }
}

Write-Header "VEEZY BACKEND SERVICE STATUS"
Write-Header "============================"
Write-Info ""

$runningServices = 0
$totalServices = $services.Count

foreach ($service in $services) {
    Write-Host "Checking $($service.Name)..." -NoNewline
    
    $portInUse = Test-PortInUse -Port $service.Port
    $httpResponds = $false
    
    if ($portInUse) {
        $httpResponds = Test-HttpEndpoint -Url $service.Url
    }
    
    if ($portInUse -and $httpResponds) {
        Write-Success " [HEALTHY]"
        $runningServices++
    }
    elseif ($portInUse) {
        Write-Warning " [RUNNING - No HTTP Response]"
        $runningServices++
    }
    else {
        Write-Error " [NOT RUNNING]"
    }
}

Write-Info ""
Write-Header "SUMMARY"
Write-Header "======="
Write-Info "Services Running: $runningServices / $totalServices"

if ($runningServices -eq $totalServices) {
    Write-Success "SUCCESS: All services are running!"
} elseif ($runningServices -gt 0) {
    Write-Warning "WARNING: Some services are not running properly"
} else {
    Write-Error "ERROR: No services are running"
}

Write-Info ""
Write-Header "QUICK ACCESS URLS"
Write-Header "================="
Write-Info "Main Gateway: http://localhost:5000"
Write-Info "Gateway Swagger: http://localhost:5000/swagger"
Write-Info "Identity Swagger: http://localhost:5001/swagger"
Write-Info "Event Swagger: http://localhost:5004/swagger"
Write-Info "Chat Swagger: http://localhost:5007/swagger"

Write-Info ""
Write-Header "PORT REFERENCE"
Write-Header "=============="
foreach ($service in $services) {
    $status = if (Test-PortInUse -Port $service.Port) { "[ACTIVE]" } else { "[FREE]" }
    Write-Info "$($service.Name): Port $($service.Port) $status"
}

Write-Info ""
Write-Info "Use 'service-manager-clean.ps1 status' for more detailed status checking."
