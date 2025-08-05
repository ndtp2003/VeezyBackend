# Script to update all Program.cs files to support PORT environment variable for Render deployment

$services = @(
    "services/EventService/EventService.API/Program.cs",
    "services/TicketService/TicketService.API/Program.cs", 
    "services/NotificationService/NotificationService.API/Program.cs",
    "services/ChatService/ChatService.API/Program.cs",
    "services/AnalyticsService/AnalyticsService.API/Program.cs",
    "services/FeedbackService/FeedbackService.API/Program.cs"
)

foreach ($file in $services) {
    if (Test-Path $file) {
        Write-Host "Updating $file..."
        
        # Read the file content
        $content = Get-Content $file -Raw
        
        # Replace the UseUrls line to support PORT environment variable
        $portPattern = 'builder\.WebHost\.UseUrls\("http://0\.0\.0\.0:\d+"\)'
        $newPortLine = '// Use PORT environment variable for Render deployment
var port = Environment.GetEnvironmentVariable("PORT") ?? "' + ($file -replace '.*(\d+)\.cs$', '$1') + '";
builder.WebHost.UseUrls($"http://0.0.0.0:{port}")'
        
        $content = $content -replace $portPattern, $newPortLine
        
        # Write back to file
        Set-Content $file $content -Encoding UTF8
        Write-Host "Updated $file"
    } else {
        Write-Host "File not found: $file"
    }
}

Write-Host "All Program.cs files updated successfully!" 