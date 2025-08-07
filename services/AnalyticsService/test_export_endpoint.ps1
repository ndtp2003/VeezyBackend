# Test script for the new export all data endpoint
# Make sure the AnalyticsService is running first

$baseUrl = "http://localhost:5001"  # Adjust port as needed
$endpoint = "/api/analytics/admin/analytics/export/all-data"

Write-Host "Testing Export All Data Endpoint..."
Write-Host "URL: $baseUrl$endpoint"

try {
    # Test without authentication (should return 401)
    Write-Host "`n1. Testing without authentication (should return 401)..."
    $response = Invoke-RestMethod -Uri "$baseUrl$endpoint" -Method GET -ErrorAction SilentlyContinue
    Write-Host "Response: $response"
}
catch {
    Write-Host "Expected error (401 Unauthorized): $($_.Exception.Message)"
}

Write-Host "`n2. Testing with authentication (requires valid admin token)..."
Write-Host "To test with authentication, you need to:"
Write-Host "1. Get a valid admin JWT token"
Write-Host "2. Use the token in the Authorization header"
Write-Host "3. The response should be an Excel file"

Write-Host "`nExample with authentication:"
Write-Host 'curl -X GET "http://localhost:5001/api/analytics/admin/analytics/export/all-data" \'
Write-Host '  -H "Authorization: Bearer YOUR_ADMIN_TOKEN" \'
Write-Host '  -o "admin-all-data-$(Get-Date -Format 'yyyyMMdd').xlsx"'

Write-Host "`nEndpoint is ready for testing!"
Write-Host "Make sure the AnalyticsService is running and you have admin credentials."
