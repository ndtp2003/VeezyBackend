# ===============================================
# Veezy Backend Service Manager (Clean Version)
# ===============================================
# Master script for managing all Veezy Backend services
# UPDATED: Emoji-free for cross-platform compatibility

param(
    [Parameter(Position=0)]
    [ValidateSet("start", "quick", "sequential", "stop", "status", "restart", "help")]
    [string]$Action = "help"
)

# Color functions for better output visibility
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

# Function to invoke other service scripts
function Invoke-ServiceScript {
    param(
        [string]$ScriptName,
        [string[]]$Arguments = @()
    )
    
    $scriptPath = Join-Path $PSScriptRoot $ScriptName
    
    if (Test-Path $scriptPath) {
        Write-Info "[EXECUTING] $ScriptName"
        if ($Arguments.Count -gt 0) {
            & $scriptPath @Arguments
        } else {
            & $scriptPath
        }
    } else {
        Write-Error "[ERROR] Script not found: $ScriptName"
        Write-Info "Expected path: $scriptPath"
        return $false
    }
}

# Validate script dependencies
function Test-ScriptDependencies {
    $requiredScripts = @(
        "start-services-sequential.ps1",
        "quick-start-all.ps1",
        "check-services-status-clean.ps1",
        "stop-all-services.ps1"
    )
    
    $missingScripts = @()
    foreach ($script in $requiredScripts) {
        $scriptPath = Join-Path $PSScriptRoot $script
        if (!(Test-Path $scriptPath)) {
            $missingScripts += $script
        }
    }
    
    if ($missingScripts.Count -gt 0) {
        Write-Warning "[WARNING] Missing required scripts:"
        foreach ($script in $missingScripts) {
            Write-Warning "  * $script"
        }
        return $false
    }
    return $true
}

# Display help information
function Show-Help {
    Write-Header "VEEZY BACKEND SERVICE MANAGER"
    Write-Header "============================="
    Write-Info ""
    Write-Info "USAGE:"
    Write-Info "  .\service-manager-clean.ps1 [action]"
    Write-Info ""
    Write-Info "ACTIONS:"
    Write-Success "  start      - Start all services (standard mode)"
    Write-Success "  quick      - Quick start all services (parallel)"
    Write-Success "  sequential - Start services one by one (recommended)"
    Write-Success "  stop       - Stop all running services"
    Write-Success "  status     - Check status of all services"
    Write-Success "  restart    - Restart all services (stop + sequential start)"
    Write-Success "  help       - Show this help message"
    Write-Info ""
    Write-Info "EXAMPLES:"
    Write-Info "  .\service-manager-clean.ps1 sequential"
    Write-Info "  .\service-manager-clean.ps1 status"
    Write-Info "  .\service-manager-clean.ps1 stop"
    Write-Info ""
    Write-Info "SERVICES MANAGED:"
    Write-Info "  * Gateway (5000) - Main entry point"
    Write-Info "  * Identity (5001) - Authentication"
    Write-Info "  * Notification (5003) - Push notifications"
    Write-Info "  * Event (5004) - Event management + AI"
    Write-Info "  * Ticket (5005) - Ticket sales"
    Write-Info "  * Analytics (5006) - Data analytics"
    Write-Info "  * Chat (5007) - Real-time chat + AI"
    Write-Info "  * Feedback (5008) - User feedback"
    Write-Info ""
    Write-Warning "NOTES:"
    Write-Info "  * Use 'sequential' for production-like startup with health checks"
    Write-Info "  * Use 'quick' for fast development testing"
    Write-Info "  * Use 'status' to verify all services are running properly"
}

# Main execution logic
Write-Header "[SERVICE-MANAGER] Veezy Backend Service Manager"
Write-Info "Action: $Action"
Write-Info ""

# Validate dependencies first
if ($Action -ne "help" -and !(Test-ScriptDependencies)) {
    Write-Error "[ERROR] Cannot proceed due to missing script dependencies"
    exit 1
}

switch ($Action.ToLower()) {
    "start" {
        Write-Header "[START] Starting all services (standard mode)"
        Invoke-ServiceScript "start-services-sequential.ps1"
    }
    
    "quick" {
        Write-Header "[QUICK] Quick starting all services (parallel)"
        Invoke-ServiceScript "quick-start-all.ps1"
    }
    
    "sequential" {
        Write-Header "[SEQUENTIAL] Starting services sequentially with health checks"
        Invoke-ServiceScript "start-services-sequential.ps1"
    }
    
    "stop" {
        Write-Header "[STOP] Stopping all services"
        Invoke-ServiceScript "stop-all-services.ps1"
    }
    
    "status" {
        Write-Header "[STATUS] Checking service status"
        Invoke-ServiceScript "check-services-status-clean.ps1"
    }
    
    "restart" {
        Write-Header "[RESTART] Restarting all services"
        Write-Info "Step 1: Stopping all services"
        Invoke-ServiceScript "stop-all-services.ps1"
        
        Write-Info "Step 2: Waiting 5 seconds for cleanup"
        Start-Sleep -Seconds 5
        
        Write-Info "Step 3: Starting services sequentially"
        Invoke-ServiceScript "start-services-sequential.ps1"
    }
    
    "help" {
        Show-Help
    }
    
    default {
        Write-Error "[ERROR] Unknown action: $Action"
        Write-Info "Use 'help' to see available actions"
        exit 1
    }
}

Write-Info ""
Write-Success "[COMPLETED] Service manager operation finished"
