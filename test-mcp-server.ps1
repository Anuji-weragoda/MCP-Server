# Test MCP Server Script

Write-Host "=== Testing Time Zone Helper MCP Server ===" -ForegroundColor Cyan
Write-Host ""

# Test 1: Get MCP Tools
Write-Host "Test 1: Getting MCP Tools List" -ForegroundColor Yellow
Write-Host "POST http://localhost:5211/mcp/tools" -ForegroundColor Gray
try {
    $response = Invoke-RestMethod -Uri 'http://localhost:5211/mcp/tools' -Method POST -ContentType 'application/json' -ErrorAction Stop
    Write-Host " Success! Found $($response.tools.Count) tools:" -ForegroundColor Green
    foreach ($tool in $response.tools) {
        Write-Host "  - $($tool.name): $($tool.description)" -ForegroundColor White
    }
    Write-Host ""
} catch {
    Write-Host " Failed: $($_.Exception.Message)" -ForegroundColor Red
    Write-Host ""
}

# Test 2: Execute get_timezone_info
Write-Host "Test 2: Execute get_timezone_info" -ForegroundColor Yellow
Write-Host "POST http://localhost:5211/mcp/execute" -ForegroundColor Gray
$body = @{
    tool = "get_timezone_info"
    parameters = @{
        timezoneId = "Pacific Standard Time"
    }
} | ConvertTo-Json

try {
    $response = Invoke-RestMethod -Uri 'http://localhost:5211/mcp/execute' -Method POST -Body $body -ContentType 'application/json' -ErrorAction Stop
    if ($response.success) {
        Write-Host " Success!" -ForegroundColor Green
        $result = $response.result | ConvertFrom-Json
        Write-Host "  Timezone: $($result.timezoneId)" -ForegroundColor White
        Write-Host "  Display Name: $($result.displayName)" -ForegroundColor White
        Write-Host "  Current Time: $($result.currentTime)" -ForegroundColor White
        Write-Host "  UTC Offset: $($result.utcOffset)" -ForegroundColor White
        Write-Host "  Is DST: $($result.isDST)" -ForegroundColor White
    } else {
        Write-Host " Failed: $($response.error)" -ForegroundColor Red
    }
    Write-Host ""
} catch {
    Write-Host "Failed: $($_.Exception.Message)" -ForegroundColor Red
    Write-Host ""
}

# Test 3: Execute convert_timezone
Write-Host "Test 3: Execute convert_timezone (PST to EST)" -ForegroundColor Yellow
Write-Host "POST http://localhost:5211/mcp/execute" -ForegroundColor Gray
$body = @{
    tool = "convert_timezone"
    parameters = @{
        sourceTimezone = "Pacific Standard Time"
        targetTimezone = "Eastern Standard Time"
        dateTime = "2025-12-31T10:00:00"
    }
} | ConvertTo-Json

try {
    $response = Invoke-RestMethod -Uri 'http://localhost:5211/mcp/execute' -Method POST -Body $body -ContentType 'application/json' -ErrorAction Stop
    if ($response.success) {
        Write-Host "Success!" -ForegroundColor Green
        $result = $response.result | ConvertFrom-Json
        Write-Host "  Source Time: $($result.sourceDateTime) $($result.sourceOffset)" -ForegroundColor White
        Write-Host "  Target Time: $($result.convertedDateTime) $($result.targetOffset)" -ForegroundColor White
        Write-Host "  Is DST: $($result.isDST)" -ForegroundColor White
    } else {
        Write-Host " Failed: $($response.error)" -ForegroundColor Red
    }
    Write-Host ""
} catch {
    Write-Host " Failed: $($_.Exception.Message)" -ForegroundColor Red
    Write-Host ""
}

# Test 4: Execute find_meeting_windows
Write-Host "Test 4: Execute find_meeting_windows (PST & EST)" -ForegroundColor Yellow
Write-Host "POST http://localhost:5211/mcp/execute" -ForegroundColor Gray
$body = @{
    tool = "find_meeting_windows"
    parameters = @{
        timezones = @("Pacific Standard Time", "Eastern Standard Time")
        workStartHour = 9
        workEndHour = 17
        date = "2025-12-31"
    }
} | ConvertTo-Json

try {
    $response = Invoke-RestMethod -Uri 'http://localhost:5211/mcp/execute' -Method POST -Body $body -ContentType 'application/json' -ErrorAction Stop
    if ($response.success) {
        Write-Host " Success!" -ForegroundColor Green
        $result = $response.result | ConvertFrom-Json
        Write-Host "  Overlapping Hours: $($result.overlappingHours.Count) hours" -ForegroundColor White
        Write-Host "  Suggested Meeting Times: $($result.suggestedMeetingTimes.Count)" -ForegroundColor White
        if ($result.suggestedMeetingTimes.Count -gt 0) {
            $firstSuggestion = $result.suggestedMeetingTimes[0]
            Write-Host "  First suggestion (UTC): $($firstSuggestion.utcTime)" -ForegroundColor White
        }
    } else {
        Write-Host " Failed: $($response.error)" -ForegroundColor Red
    }
    Write-Host ""
} catch {
    Write-Host " Failed: $($_.Exception.Message)" -ForegroundColor Red
    Write-Host ""
}

# Test 5: Execute calculate_countdown
Write-Host "Test 5: Execute calculate_countdown" -ForegroundColor Yellow
Write-Host "POST http://localhost:5211/mcp/execute" -ForegroundColor Gray
$futureDate = (Get-Date).AddDays(30).ToString("yyyy-MM-ddTHH:mm:ss")
$body = @{
    tool = "calculate_countdown"
    parameters = @{
        targetDateTime = $futureDate
        sourceTimezone = "UTC"
    }
} | ConvertTo-Json

try {
    $response = Invoke-RestMethod -Uri 'http://localhost:5211/mcp/execute' -Method POST -Body $body -ContentType 'application/json' -ErrorAction Stop
    if ($response.success) {
        Write-Host "Success!" -ForegroundColor Green
        $result = $response.result | ConvertFrom-Json
        Write-Host "  Target: $futureDate" -ForegroundColor White
        Write-Host "  Days: $($result.days)" -ForegroundColor White
        Write-Host "  Hours: $($result.hours)" -ForegroundColor White
        Write-Host "  Minutes: $($result.minutes)" -ForegroundColor White
        Write-Host "  Is Past: $($result.isPast)" -ForegroundColor White
    } else {
        Write-Host " Failed: $($response.error)" -ForegroundColor Red
    }
    Write-Host ""
} catch {
    Write-Host " Failed: $($_.Exception.Message)" -ForegroundColor Red
    Write-Host ""
}

# Test 6: Execute calculate_business_days
Write-Host "Test 6: Execute calculate_business_days" -ForegroundColor Yellow
Write-Host "POST http://localhost:5211/mcp/execute" -ForegroundColor Gray
$body = @{
    tool = "calculate_business_days"
    parameters = @{
        startDate = "2025-01-01"
        endDate = "2025-01-31"
        countryCode = "US"
    }
} | ConvertTo-Json

try {
    $response = Invoke-RestMethod -Uri 'http://localhost:5211/mcp/execute' -Method POST -Body $body -ContentType 'application/json' -ErrorAction Stop
    if ($response.success) {
        Write-Host " Success!" -ForegroundColor Green
        $result = $response.result | ConvertFrom-Json
        Write-Host "  Total Days: $($result.totalDays)" -ForegroundColor White
        Write-Host "  Business Days: $($result.businessDays)" -ForegroundColor White
        Write-Host "  Weekend Days: $($result.weekendDays)" -ForegroundColor White
        Write-Host "  Holidays: $($result.holidays.Count)" -ForegroundColor White
    } else {
        Write-Host " Failed: $($response.error)" -ForegroundColor Red
    }
    Write-Host ""
} catch {
    Write-Host " Failed: $($_.Exception.Message)" -ForegroundColor Red
    Write-Host ""
}

# Test 7: Test invalid tool
Write-Host "Test 7: Test invalid tool (should fail gracefully)" -ForegroundColor Yellow
Write-Host "POST http://localhost:5211/mcp/execute" -ForegroundColor Gray
$body = @{
    tool = "nonexistent_tool"
    parameters = @{}
} | ConvertTo-Json

try {
    $response = Invoke-RestMethod -Uri 'http://localhost:5211/mcp/execute' -Method POST -Body $body -ContentType 'application/json' -ErrorAction Stop
    if ($response.success) {
        Write-Host " Unexpected success!" -ForegroundColor Red
    } else {
        Write-Host " Correctly failed: $($response.error)" -ForegroundColor Green
    }
    Write-Host ""
} catch {
    Write-Host " Correctly returned error status" -ForegroundColor Green
    Write-Host ""
}

Write-Host "=== MCP Server Testing Complete ===" -ForegroundColor Cyan
