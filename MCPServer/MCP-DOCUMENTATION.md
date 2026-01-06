# Model Context Protocol (MCP) Implementation

This document describes the MCP implementation for the Time Zone Helper server.

## Overview

The Time Zone Helper MCP server implements the Model Context Protocol specification, allowing AI models and agents to discover and execute timezone-related operations through a standardized interface.

## Architecture

### Components

1. **MCPModels.cs** - Core MCP protocol data structures
   - `MCPToolDefinition` - Tool metadata and schema
   - `MCPInputSchema` - JSON Schema for tool parameters
   - `MCPExecuteRequest` - Tool execution request
   - `MCPExecuteResponse` - Tool execution response

2. **MCPToolRegistry.cs** - Tool registration and discovery
   - Maintains catalog of all available tools
   - Provides JSON Schema definitions for each tool
   - Implements `GetToolDefinitions()` for tool discovery

3. **MCPExecutor.cs** - Tool execution engine
   - Routes tool calls to appropriate service methods
   - Handles parameter parsing and validation
   - Returns results in MCP format

## MCP Protocol Endpoints

### 1. Tool Discovery: POST /mcp/tools

Returns all available tool definitions following MCP specification.

**Request:**
```http
POST /mcp/tools
Content-Type: application/json
```

**Response:**
```json
{
  "tools": [
    {
      "name": "convert_timezone",
      "description": "Convert a datetime from one timezone to another...",
      "inputSchema": {
        "type": "object",
        "properties": {
          "sourceTimezone": {
            "type": "string",
            "description": "Source timezone identifier"
          },
          "targetTimezone": {
            "type": "string",
            "description": "Target timezone identifier"
          },
          "dateTime": {
            "type": "string",
            "format": "date-time",
            "description": "The datetime to convert"
          }
        },
        "required": ["sourceTimezone", "targetTimezone", "dateTime"]
      }
    }
  ]
}
```

### 2. Tool Execution: POST /mcp/execute

Executes a specific tool with provided parameters.

**Request:**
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

**Success Response:**
```json
{
  "success": true,
  "result": {
    "convertedDateTime": "2025-12-31T13:00:00",
    "sourceOffset": "-08:00",
    "targetOffset": "-05:00",
    "isDST": false
  }
}
```

**Error Response:**
```json
{
  "success": false,
  "error": "Invalid timezone: Invalid Timezone"
}
```

## Available Tools

### 1. list_timezones
**Purpose:** Get all available timezones with optional search filter

**Parameters:**
- `search` (optional, string) - Filter timezones by ID, display name, or standard name

**Example:**
```json
{
  "tool": "list_timezones",
  "parameters": {
    "search": "Pacific"
  }
}
```

### 2. get_timezone_info
**Purpose:** Get detailed information about a specific timezone

**Parameters:**
- `timezoneId` (required, string) - Timezone identifier

**Example:**
```json
{
  "tool": "get_timezone_info",
  "parameters": {
    "timezoneId": "Pacific Standard Time"
  }
}
```

### 3. convert_timezone
**Purpose:** Convert datetime from one timezone to another

**Parameters:**
- `sourceTimezone` (required, string) - Source timezone identifier
- `targetTimezone` (required, string) - Target timezone identifier
- `dateTime` (required, string) - ISO 8601 datetime

**Example:**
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

### 4. find_meeting_windows
**Purpose:** Find optimal meeting times across multiple timezones

**Parameters:**
- `timezones` (required, array of strings) - List of timezone identifiers
- `workStartHour` (required, integer 0-23) - Work day start hour
- `workEndHour` (required, integer 0-23) - Work day end hour
- `date` (required, string) - Date in ISO 8601 format

**Example:**
```json
{
  "tool": "find_meeting_windows",
  "parameters": {
    "timezones": ["Pacific Standard Time", "Eastern Standard Time"],
    "workStartHour": 9,
    "workEndHour": 17,
    "date": "2025-12-31"
  }
}
```

### 5. calculate_countdown
**Purpose:** Calculate countdown to a target datetime

**Parameters:**
- `targetDateTime` (required, string) - Target datetime in ISO 8601 format
- `sourceTimezone` (required, string) - Timezone of the target datetime

**Example:**
```json
{
  "tool": "calculate_countdown",
  "parameters": {
    "targetDateTime": "2026-01-01T00:00:00",
    "sourceTimezone": "Pacific Standard Time"
  }
}
```

### 6. calculate_business_days
**Purpose:** Calculate business days between two dates

**Parameters:**
- `startDate` (required, string) - Start date in ISO 8601 format
- `endDate` (required, string) - End date in ISO 8601 format
- `countryCode` (optional, string) - Country code for holidays (default: "US")

**Example:**
```json
{
  "tool": "calculate_business_days",
  "parameters": {
    "startDate": "2025-01-01",
    "endDate": "2025-12-31",
    "countryCode": "US"
  }
}
```

## Error Handling

All MCP endpoints follow consistent error handling:

1. **400 Bad Request** - Invalid parameters or missing required fields
   ```json
   {
     "success": false,
     "error": "timezoneId is required"
   }
   ```

2. **500 Internal Server Error** - Server-side errors
   ```json
   {
     "success": false,
     "error": "An unexpected error occurred"
   }
   ```

## Integration with AI Models

### Claude/GPT Integration

AI models can discover available tools by calling `/mcp/tools`, then execute them via `/mcp/execute`:

```python
# Python example
import requests

# Discover tools
tools_response = requests.post("http://localhost:5000/mcp/tools")
tools = tools_response.json()["tools"]

# Execute a tool
execute_response = requests.post(
    "http://localhost:5000/mcp/execute",
    json={
        "tool": "convert_timezone",
        "parameters": {
            "sourceTimezone": "Pacific Standard Time",
            "targetTimezone": "Eastern Standard Time",
            "dateTime": "2025-12-31T10:00:00"
        }
    }
)
result = execute_response.json()
```

### JavaScript/TypeScript Integration

```typescript
// Discover tools
const toolsResponse = await fetch('http://localhost:5000/mcp/tools', {
  method: 'POST',
  headers: { 'Content-Type': 'application/json' }
});
const { tools } = await toolsResponse.json();

// Execute a tool
const executeResponse = await fetch('http://localhost:5000/mcp/execute', {
  method: 'POST',
  headers: { 'Content-Type': 'application/json' },
  body: JSON.stringify({
    tool: 'convert_timezone',
    parameters: {
      sourceTimezone: 'Pacific Standard Time',
      targetTimezone: 'Eastern Standard Time',
      dateTime: '2025-12-31T10:00:00'
    }
  })
});
const result = await executeResponse.json();
```

## Testing

Use the provided `mcp-tests.http` file to test all MCP endpoints with the REST Client extension in VS Code.

## Compliance

This implementation follows the Model Context Protocol specification for:
- Tool discovery and registration
- JSON Schema-based parameter validation
- Standardized execution interface
- Consistent error handling
