# Update Lambda HOLIDAYS environment variable with US federal holidays for 2026-2027
# This script updates the AWS Lambda function with proper US federal holidays

$FunctionName = "TimeZone-MCP-Server-MCPServerFunction-6PlJmV1xfKsz"
$Region = "ap-south-1"

# US Federal Holidays for 2026 and 2027 in the "new format" (date ranges with timezones)
$HolidaysJson = @'
{"US":[{"Start":"2026-01-01T00:00:00-05:00","End":"2026-01-01T23:59:59-05:00"},{"Start":"2026-01-19T00:00:00-05:00","End":"2026-01-19T23:59:59-05:00"},{"Start":"2026-02-16T00:00:00-05:00","End":"2026-02-16T23:59:59-05:00"},{"Start":"2026-05-25T00:00:00-05:00","End":"2026-05-25T23:59:59-05:00"},{"Start":"2026-06-19T00:00:00-05:00","End":"2026-06-19T23:59:59-05:00"},{"Start":"2026-07-04T00:00:00-05:00","End":"2026-07-04T23:59:59-05:00"},{"Start":"2026-09-07T00:00:00-05:00","End":"2026-09-07T23:59:59-05:00"},{"Start":"2026-10-12T00:00:00-05:00","End":"2026-10-12T23:59:59-05:00"},{"Start":"2026-11-11T00:00:00-05:00","End":"2026-11-11T23:59:59-05:00"},{"Start":"2026-11-26T00:00:00-05:00","End":"2026-11-26T23:59:59-05:00"},{"Start":"2026-12-25T00:00:00-05:00","End":"2026-12-25T23:59:59-05:00"},{"Start":"2027-01-01T00:00:00-05:00","End":"2027-01-01T23:59:59-05:00"},{"Start":"2027-01-18T00:00:00-05:00","End":"2027-01-18T23:59:59-05:00"},{"Start":"2027-02-15T00:00:00-05:00","End":"2027-02-15T23:59:59-05:00"},{"Start":"2027-05-31T00:00:00-05:00","End":"2027-05-31T23:59:59-05:00"},{"Start":"2027-06-19T00:00:00-05:00","End":"2027-06-19T23:59:59-05:00"},{"Start":"2027-07-04T00:00:00-05:00","End":"2027-07-04T23:59:59-05:00"},{"Start":"2027-09-06T00:00:00-05:00","End":"2027-09-06T23:59:59-05:00"},{"Start":"2027-10-11T00:00:00-05:00","End":"2027-10-11T23:59:59-05:00"},{"Start":"2027-11-11T00:00:00-05:00","End":"2027-11-11T23:59:59-05:00"},{"Start":"2027-11-25T00:00:00-05:00","End":"2027-11-25T23:59:59-05:00"},{"Start":"2027-12-25T00:00:00-05:00","End":"2027-12-25T23:59:59-05:00"}],"UK":[{"Start":"","End":""}],"AU":[{"Start":"","End":""}],"NZ":[{"Start":"","End":""}]}
'@

Write-Host "Updating Lambda function: $FunctionName" -ForegroundColor Cyan
Write-Host "Region: $Region" -ForegroundColor Cyan
Write-Host ""
Write-Host "This will add 22 US federal holidays (11 for 2026, 11 for 2027)" -ForegroundColor Yellow
Write-Host "Holidays included:" -ForegroundColor Yellow
Write-Host "  - New Year's Day (Jan 1)" -ForegroundColor White
Write-Host "  - Martin Luther King Jr. Day (3rd Mon in Jan)" -ForegroundColor White
Write-Host "  - Presidents' Day (3rd Mon in Feb)" -ForegroundColor White
Write-Host "  - Memorial Day (Last Mon in May)" -ForegroundColor White
Write-Host "  - Juneteenth (Jun 19)" -ForegroundColor White
Write-Host "  - Independence Day (Jul 4)" -ForegroundColor White
Write-Host "  - Labor Day (1st Mon in Sep)" -ForegroundColor White
Write-Host "  - Columbus Day (2nd Mon in Oct)" -ForegroundColor White
Write-Host "  - Veterans Day (Nov 11)" -ForegroundColor White
Write-Host "  - Thanksgiving (4th Thu in Nov)" -ForegroundColor White
Write-Host "  - Christmas (Dec 25)" -ForegroundColor White
Write-Host ""

# Get current function configuration
Write-Host "Fetching current Lambda configuration..." -ForegroundColor Cyan
try {
    $currentConfig = aws lambda get-function-configuration `
        --function-name $FunctionName `
        --region $Region `
        --output json | ConvertFrom-Json
    
    Write-Host "Current environment variables:" -ForegroundColor Green
    $currentConfig.Environment.Variables | ConvertTo-Json -Depth 10
    Write-Host ""
} catch {
    Write-Host "Warning: Could not fetch current configuration: $_" -ForegroundColor Yellow
    Write-Host ""
}

# Update the environment variable
Write-Host "Updating HOLIDAYS environment variable..." -ForegroundColor Cyan

try {
    $result = aws lambda update-function-configuration `
        --function-name $FunctionName `
        --region $Region `
        --environment "Variables={HOLIDAYS='$HolidaysJson'}" `
        --output json
    
    Write-Host ""
    Write-Host "Successfully updated Lambda function!" -ForegroundColor Green
    Write-Host ""
    Write-Host "Updated configuration:" -ForegroundColor Green
    $result | ConvertFrom-Json | Select-Object FunctionName, LastModified, State | Format-List
    
    Write-Host ""
    Write-Host "Note: The Lambda function may take a few moments to apply the changes." -ForegroundColor Yellow
    Write-Host "Wait for the function State to change from 'Pending' to 'Active' before testing." -ForegroundColor Yellow
    Write-Host ""
    Write-Host "To verify the update, call view_holidays with countryCode 'US'" -ForegroundColor Cyan
    
} catch {
    Write-Host ""
    Write-Host "ERROR: Failed to update Lambda function!" -ForegroundColor Red
    Write-Host $_.Exception.Message -ForegroundColor Red
    Write-Host ""
    Write-Host "Make sure you have:" -ForegroundColor Yellow
    Write-Host "  1. AWS CLI installed and configured" -ForegroundColor White
    Write-Host "  2. Valid AWS credentials with Lambda update permissions" -ForegroundColor White
    Write-Host "  3. Correct function name and region" -ForegroundColor White
    exit 1
}
