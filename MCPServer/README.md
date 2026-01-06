# Time Zone Helper MCP Server

A .NET 8 Web API server implementing the Model Context Protocol (MCP) for time zone operations and conversions.

## Features

- ✅ **MCP Protocol Support** - Full Model Context Protocol implementation for AI integration
- ✅ **Comprehensive Validation** - Input validation with DataAnnotations and custom validators
- ✅ **Global Error Handling** - Consistent error responses across all endpoints
- ✅ Time zone listing and details
- ✅ Time zone conversion between any two time zones
- ✅ Current time lookup for any time zone
- ✅ Meeting window finder across multiple timezones
- ✅ Countdown calculator with timezone support
- ✅ Business days calculator with US federal holidays
- ✅ Health check endpoint
- ✅ CORS configuration
- ✅ Swagger/OpenAPI documentation
- ✅ Docker support

## Prerequisites

- .NET 8 SDK
- Docker (optional, for containerized deployment)

## Getting Started

### Running Locally

1. Restore dependencies:
```bash
dotnet restore
```

2. Run the application:
```bash
dotnet run
```

3. Access Swagger UI at: `https://localhost:5001` or `http://localhost:5000`

### Running with Docker

1. Build the Docker image:
```bash
docker build -t timezone-helper-mcp .
```

2. Run the container:
```bash
docker run -p 5000:8080 timezone-helper-mcp
```

Or use Docker Compose:
```bash
docker-compose up
```

## API Endpoints

### Health Check
- `GET /health` - Check service health

### MCP Protocol Endpoints

The server implements the Model Context Protocol (MCP) for AI model integration.

#### Get Tool Definitions
- `POST /mcp/tools` - Get all available MCP tool definitions
  - **Returns:** List of tool definitions with JSON schemas
  - **Format:** MCP-compliant tool specification

#### Execute Tool
- `POST /mcp/execute` - Execute an MCP tool call
  - **Request Body:**
    ```json
    {
      "tool": "convert_timezone",
      "parameters": {
        "sourceTimezone": "Pacific Standard Time",
        "targetTimezone": "Eastern Standard Time",
        "dateTime": "2025-12-31T10:00:00"
      }
    }
    ```
  - **Returns:** Tool execution result in MCP format
  - **Status Codes:**
    - `200`: Success
    - `400`: Invalid tool or parameters
    - `500`: Server error

#### Available MCP Tools:
1. **list_timezones** - List all available timezones with optional search
2. **get_timezone_info** - Get detailed timezone information
3. **convert_timezone** - Convert datetime between timezones
4. **find_meeting_windows** - Find optimal meeting times
5. **calculate_countdown** - Calculate countdown to target date
6. **calculate_business_days** - Calculate business days between dates

### Time Zone Operations

#### List All Timezones
- `GET /api/timezone/list?search={query}` - Get all available timezones
  - **Query Parameters:**
    - `search` (optional): Filter timezones by ID, display name, or standard name
  - **Returns:** List of timezones with count

#### Get Timezone Information
- `GET /api/timezone/info/{timezoneId}` - Get detailed information about a specific timezone
  - **Path Parameters:**
    - `timezoneId`: Timezone ID (URL encoded for spaces, e.g., `Pacific%20Standard%20Time`)
  - **Returns:** Timezone details including current time, UTC offset, DST status, standard and daylight names
  - **Status Codes:**
    - `200`: Success
    - `400`: Invalid timezone ID

#### Convert Timezone
- `POST /api/timezone/convert` - Convert datetime between timezones
  - **Request Body:**
    ```json
    {
      "sourceTimezone": "Pacific Standard Time",
      "targetTimezone": "Eastern Standard Time",
      "dateTime": "2025-12-31T10:00:00"
    }
    ```
  - **Returns:** Converted datetime with source/target offsets and DST status
  - **Status Codes:**
    - `200`: Success
    - `400`: Invalid input or timezone

#### Find Meeting Windows
- `POST /api/timezone/meeting-finder` - Find optimal meeting times across multiple timezones
  - **Request Body:**
    ```json
    {
      "timezones": ["Pacific Standard Time", "Eastern Standard Time", "GMT Standard Time"],
      "workStartHour": 9,
      "workEndHour": 17,
      "date": "2025-12-31"
    }
    ```
  - **Returns:** Overlapping time slots and suggested meeting times
  - **Status Codes:**
    - `200`: Success
    - `400`: Invalid input

#### Calculate Countdown
- `POST /api/timezone/countdown` - Calculate countdown to a target datetime
  - **Request Body:**
    ```json
    {
      "targetDateTime": "2026-01-01T00:00:00",
      "sourceTimezone": "Pacific Standard Time"
    }
    ```
  - **Returns:** Days, hours, minutes, seconds remaining, and isPast flag
  - **Status Codes:**
    - `200`: Success
    - `400`: Invalid input

#### Calculate Business Days
- `POST /api/timezone/business-days` - Calculate business days between dates
  - **Request Body:**
    ```json
    {
      "startDate": "2025-01-01",
      "endDate": "2025-12-31",
      "countryCode": "US"
    }
    ```
  - **Returns:** Business days count, total days, and list of holidays
  - **Status Codes:**
    - `200`: Success
    - `400`: Invalid date range

## Configuration

Configure allowed origins in `appsettings.json`:
```json
{
  "AllowedOrigins": [
    "https://yourdomain.com"
  ]
}
```

## Project Structure

```
MCPServer/
├── Program.cs                 # Main application with API endpoints
├── appsettings.json           # Configuration
├── Dockerfile                 # Docker configuration
├── Models/                    # DTOs for API requests/responses
│   ├── TimezoneConversionDtos.cs
│   ├── TimezoneInfoDtos.cs
│   ├── MeetingFinderDtos.cs
│   ├── CountdownDtos.cs
│   └── BusinessDaysDtos.cs
├── Services/                  # Business logic
│   ├── ITimezoneService.cs
│   └── TimezoneService.cs
├── MCP/                       # Model Context Protocol implementation
│   ├── MCPModels.cs          # MCP protocol data structures
│   ├── MCPToolRegistry.cs    # Tool registration and discovery
│   └── MCPExecutor.cs        # Tool execution engine
├── Validation/               # Validation utilities
│   └── TimezoneValidator.cs  # Static validator class
├── Exceptions/               # Custom exceptions
│   ├── CustomExceptions.cs   # ValidationException, NotFoundException
│   └── ErrorResponse.cs      # Consistent error format
├── Middleware/               # Custom middleware
│   └── ExceptionHandlerMiddleware.cs
├── api-tests.http            # REST API test examples
├── mcp-tests.http            # MCP protocol test examples
├── validation-tests.http     # Validation and error handling tests
└── MCP-DOCUMENTATION.md      # Detailed MCP documentation
└── VALIDATION-DOCUMENTATION.md  # Validation and error handling guide
```

## MCP Integration
Validation & Error Handling

The server implements comprehensive validation with consistent error responses:

**Error Response Format:**
```json
{
  "error": "Error message",
  "statusCode": 400,
  "details": { "field": ["Error details"] },
  "timestamp": "2025-12-31T12:00:00Z",
 hree HTTP test files are provided for use with REST Client extension:
- `api-tests.http` - Test all REST API endpoints
- `mcp-tests.http` - Test MCP protocol endpoints
- `validation-tests.http` - Test validation and error handling

**Features:**
- Custom exception classes (ValidationException, NotFoundException)
- Global exception handler middleware
- DataAnnotations on all DTOs
- TimezoneValidator utility class
- Field-level validation errors

See [VALIDATION-DOCUMENTATION.md](VALIDATION-DOCUMENTATION.md) for complete guide.

## 
This server fully implements the Model Context Protocol, making it easy to integrate with AI models and agents.

**Quick Start:**
1. Discover available tools: `POST /mcp/tools`
2. Execute a tool: `POST /mcp/execute`

See [MCP-DOCUMENTATION.md](MCP-DOCUMENTATION.md) for complete integration guide.

## Testing

Two HTTP test files are provided for use with REST Client extension:
- `api-tests.http` - Test all REST API endpoints
- `mcp-tests.http` - Test MCP protocol endpoints
- `validation-tests.http` - Test validation scenarios

## Testing

The project includes a comprehensive test suite with **80 tests**:

- **26 Unit Tests** - TimezoneService business logic
- **19 Integration Tests** - API endpoints end-to-end
- **35 Validation Tests** - Input validation

### Running Tests

```bash
# Quick start
.\run-tests.ps1

# Or use dotnet CLI
cd MCPServer.Tests
dotnet test --verbosity normal

# Run specific test class
dotnet test --filter "FullyQualifiedName~TimezoneServiceTests"

# With code coverage
dotnet test --collect:"XPlat Code Coverage"
```

### Test Coverage

- ✅ Timezone conversion with DST transitions
- ✅ Meeting window finder for multiple timezones
- ✅ Business days calculations with holidays
- ✅ All REST API endpoints
- ✅ MCP protocol endpoints
- ✅ Validation and error handling
- ✅ Edge cases and invalid inputs

See [TESTING-GUIDE.md](../TESTING-GUIDE.md) for detailed testing documentation.

## Development

The project uses:
- Minimal API approach
- xUnit testing framework
- FluentAssertions for readable tests
- WebApplicationFactory for integration tests
- Health checks
- Swagger/OpenAPI for documentation
- CORS for cross-origin requests
- Docker for containerization

## License

MIT
