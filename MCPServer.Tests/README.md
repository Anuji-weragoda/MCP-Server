# MCPServer.Tests

Comprehensive test suite for the Time Zone Helper MCP Server.

## Test Structure

```
MCPServer.Tests/
├── Services/
│   └── TimezoneServiceTests.cs       # Unit tests for TimezoneService
├── Integration/
│   └── ApiIntegrationTests.cs        # Integration tests for API endpoints
└── Validation/
    └── TimezoneValidatorTests.cs     # Unit tests for TimezoneValidator
```

## Test Categories

### 1. Service Unit Tests (TimezoneServiceTests.cs)

Tests the business logic in `TimezoneService`:

- **ConvertTimezone Tests** (6 tests)
  - Basic timezone conversions
  - DST (Daylight Saving Time) transitions
  - UTC to multiple timezone conversions
  - Invalid timezone handling
  - Same source/target timezone
  
- **GetTimezoneInfo Tests** (2 tests)
  - Valid timezone info retrieval
  - Invalid timezone error handling
  
- **FindMeetingWindows Tests** (6 tests)
  - Overlapping work hours between timezones
  - No overlap scenarios
  - Multiple timezone coordination
  - Different work hours
  - Invalid timezone/work hours error handling
  
- **CalculateCountdown Tests** (3 tests)
  - Future date countdown
  - Past date countdown
  - Invalid timezone error handling
  
- **CalculateBusinessDays Tests** (7 tests)
  - Same week calculations
  - Multiple weeks spanning
  - Holiday exclusions
  - Weekend-only periods
  - Christmas week special case
  - Full year calculations
  - Invalid date range error handling
  
- **Validation Tests** (2 tests)
  - Timezone ID validation
  - Getting all timezone IDs

**Total: 26 unit tests**

### 2. Integration Tests (ApiIntegrationTests.cs)

Tests all API endpoints end-to-end using `WebApplicationFactory`:

- **Health Check** (1 test)
- **Timezone List** (2 tests)
- **Timezone Info** (2 tests)
- **Convert Timezone** (3 tests)
- **Meeting Finder** (3 tests)
- **Countdown** (2 tests)
- **Business Days** (2 tests)
- **MCP Protocol** (3 tests)
- **Error Handling** (1 test)

**Total: 19 integration tests**

### 3. Validation Tests (TimezoneValidatorTests.cs)

Tests the validation utility class:

- **IsValidTimezoneId** (7 theory tests)
- **ValidateTimezoneId** (4 tests)
- **IsValidDateTime** (5 theory tests)
- **IsValidDate** (4 theory tests)
- **IsValidWorkHour** (7 theory tests)
- **ValidateWorkHours** (4 tests)
- **ValidateDateRange** (3 tests)
- **GetValidTimezoneIds** (1 test)

**Total: 35 validation tests**

## Running Tests

### Prerequisites

- .NET 8 SDK
- Visual Studio 2022, VS Code, or Rider

### Command Line

```bash
# Restore dependencies
dotnet restore MCPServer.Tests/MCPServer.Tests.csproj

# Build tests
dotnet build MCPServer.Tests/MCPServer.Tests.csproj

# Run all tests
dotnet test MCPServer.Tests/MCPServer.Tests.csproj

# Run tests with detailed output
dotnet test MCPServer.Tests/MCPServer.Tests.csproj --verbosity normal

# Run specific test class
dotnet test --filter "FullyQualifiedName~TimezoneServiceTests"

# Run specific test method
dotnet test --filter "FullyQualifiedName~ConvertTimezone_PacificToEastern_ShouldConvertCorrectly"
```

### PowerShell Script

```powershell
# Run the included test runner script
.\run-tests.ps1
```

### Visual Studio

1. Open the solution in Visual Studio
2. Open Test Explorer (Test > Test Explorer)
3. Click "Run All" to run all tests
4. Use the search box to filter specific tests

### VS Code

1. Install the ".NET Core Test Explorer" extension
2. Tests will appear in the Test Explorer panel
3. Click the play button next to tests to run them

## Code Coverage

To generate code coverage reports:

```bash
# Run tests with coverage collection
dotnet test MCPServer.Tests/MCPServer.Tests.csproj --collect:"XPlat Code Coverage"

# Coverage report will be generated in TestResults folder
```

To generate HTML reports, install `reportgenerator`:

```bash
# Install reportgenerator
dotnet tool install -g dotnet-reportgenerator-globaltool

# Generate HTML report
reportgenerator -reports:"**/coverage.cobertura.xml" -targetdir:"coveragereport" -reporttypes:Html

# Open report
start coveragereport/index.html
```

## Test Technologies

- **xUnit**: Testing framework
- **FluentAssertions**: Fluent assertion library for readable tests
- **Microsoft.AspNetCore.Mvc.Testing**: WebApplicationFactory for integration tests
- **Moq**: Mocking framework (available but not used yet)
- **coverlet.collector**: Code coverage collection

## Test Best Practices

1. **AAA Pattern**: All tests follow Arrange-Act-Assert pattern
2. **Descriptive Names**: Test names clearly describe what is being tested
3. **One Assertion Per Test**: Each test focuses on a single behavior
4. **Fast Tests**: Unit tests run in milliseconds
5. **Isolated Tests**: No dependencies between tests
6. **Realistic Data**: Tests use realistic timezones and dates

## Continuous Integration

These tests are designed to run in CI/CD pipelines:

```yaml
# Example GitHub Actions workflow
- name: Run Tests
  run: dotnet test MCPServer.Tests/MCPServer.Tests.csproj --no-build --verbosity normal
```

## Test Coverage Summary

| Component | Tests | Coverage |
|-----------|-------|----------|
| TimezoneService | 26 | All public methods |
| API Endpoints | 19 | All REST & MCP endpoints |
| Validation | 35 | All validation methods |
| **Total** | **80** | **Comprehensive** |

## Known Test Cases

### DST Transitions
- Summer (DST active): July 15, 2025
- Winter (Standard time): December 31, 2025

### US Federal Holidays (2025)
- New Year's Day: January 1
- MLK Day: 3rd Monday of January
- Presidents' Day: 3rd Monday of February
- Memorial Day: Last Monday of May
- Independence Day: July 4
- Labor Day: 1st Monday of September
- Columbus Day: 2nd Monday of October
- Veterans Day: November 11
- Thanksgiving: 4th Thursday of November
- Christmas: December 25

## Troubleshooting

### Tests Not Discovered
- Ensure test project references main project
- Rebuild the solution
- Restart Test Explorer

### Integration Tests Failing
- Check if ports are available
- Ensure main project compiles without errors
- Verify WebApplicationFactory configuration

### Coverage Not Collected
- Ensure coverlet.collector package is installed
- Use correct --collect syntax
- Check TestResults folder for coverage files

## Contributing

When adding new features:

1. Write tests first (TDD approach)
2. Ensure all tests pass
3. Maintain code coverage above 80%
4. Follow existing test patterns
5. Update this README with new test categories
