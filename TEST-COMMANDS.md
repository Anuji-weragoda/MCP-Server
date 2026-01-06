### Quick Test Commands ###

# Run all tests
dotnet test MCPServer.Tests/MCPServer.Tests.csproj

# Run with detailed output
dotnet test MCPServer.Tests/MCPServer.Tests.csproj --verbosity normal

# Run unit tests only
dotnet test --filter "FullyQualifiedName~TimezoneServiceTests"

# Run integration tests only
dotnet test --filter "FullyQualifiedName~ApiIntegrationTests"

# Run validation tests only
dotnet test --filter "FullyQualifiedName~TimezoneValidatorTests"

# Run specific test
dotnet test --filter "FullyQualifiedName~ConvertTimezone_PacificToEastern"

# Run with code coverage
dotnet test --collect:"XPlat Code Coverage"

# Watch mode (re-run on changes)
dotnet watch test

### Test Categories ###

Unit Tests (26):
  - ConvertTimezone: 6 tests
  - GetTimezoneInfo: 2 tests
  - FindMeetingWindows: 6 tests
  - CalculateCountdown: 3 tests
  - CalculateBusinessDays: 7 tests
  - Validation: 2 tests

Integration Tests (19):
  - Health Check: 1 test
  - Timezone List: 2 tests
  - Timezone Info: 2 tests
  - Convert Timezone: 3 tests
  - Meeting Finder: 3 tests
  - Countdown: 2 tests
  - Business Days: 2 tests
  - MCP Protocol: 3 tests
  - Error Handling: 1 test

Validation Tests (35):
  - IsValidTimezoneId: 7 tests
  - ValidateTimezoneId: 4 tests
  - IsValidDateTime: 5 tests
  - IsValidDate: 4 tests
  - IsValidWorkHour: 7 tests
  - ValidateWorkHours: 4 tests
  - ValidateDateRange: 3 tests
  - GetValidTimezoneIds: 1 test

Total: 80 Tests

### PowerShell Test Runner ###

.\run-tests.ps1

This script will:
1. Restore dependencies
2. Build test project
3. Run all tests
4. Show summary

### Visual Studio ###

1. Open Test Explorer (Test > Test Explorer)
2. Click "Run All" button
3. View results in explorer

### VS Code ###

1. Install ".NET Core Test Explorer" extension
2. Tests appear in Test Explorer sidebar
3. Click play button to run

### CI/CD Integration ###

GitHub Actions:
  - run: dotnet test MCPServer.Tests/MCPServer.Tests.csproj --no-build

Azure DevOps:
  - script: dotnet test MCPServer.Tests/MCPServer.Tests.csproj
