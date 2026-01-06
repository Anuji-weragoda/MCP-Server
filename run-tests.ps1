# PowerShell script to run all tests

Write-Host "Time Zone Helper MCP Server - Test Runner" -ForegroundColor Cyan
Write-Host "=========================================" -ForegroundColor Cyan
Write-Host ""

# Check if .NET is installed
if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    Write-Host "Error: .NET SDK is not installed or not in PATH" -ForegroundColor Red
    exit 1
}

Write-Host "1. Restoring dependencies..." -ForegroundColor Yellow
dotnet restore MCPServer.Tests/MCPServer.Tests.csproj
if ($LASTEXITCODE -ne 0) {
    Write-Host "Failed to restore dependencies" -ForegroundColor Red
    exit 1
}

Write-Host ""
Write-Host "2. Building test project..." -ForegroundColor Yellow
dotnet build MCPServer.Tests/MCPServer.Tests.csproj --no-restore
if ($LASTEXITCODE -ne 0) {
    Write-Host "Failed to build test project" -ForegroundColor Red
    exit 1
}

Write-Host ""
Write-Host "3. Running all tests..." -ForegroundColor Yellow
dotnet test MCPServer.Tests/MCPServer.Tests.csproj --no-build --verbosity normal
if ($LASTEXITCODE -ne 0) {
    Write-Host "Tests failed" -ForegroundColor Red
    exit 1
}

Write-Host ""
Write-Host "=========================================" -ForegroundColor Cyan
Write-Host "All tests completed successfully!" -ForegroundColor Green
Write-Host ""

# Optional: Run tests with coverage
Write-Host "To run tests with code coverage, use:" -ForegroundColor Cyan
Write-Host "  dotnet test MCPServer.Tests/MCPServer.Tests.csproj --collect:'XPlat Code Coverage'" -ForegroundColor White
Write-Host ""
