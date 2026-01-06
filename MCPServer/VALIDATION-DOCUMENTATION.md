# Validation and Error Handling Documentation

This document describes the validation and error handling implementation for the Time Zone Helper MCP Server.

## Overview

The server implements comprehensive validation and error handling with:
- Custom exception classes
- Global exception handler middleware
- Consistent error response format
- DataAnnotations on DTOs
- Static validator utility class

## Custom Exceptions

### ValidationException
Thrown when input validation fails.

**Properties:**
- `Message` - Error message
- `ValidationErrors` - Dictionary of field-specific errors

**Usage:**
```csharp
throw new ValidationException(
    "Invalid timezone ID: 'Bad Timezone'",
    new Dictionary<string, string[]>
    {
        ["timezoneId"] = new[] { "The timezone 'Bad Timezone' does not exist..." }
    }
);
```

### NotFoundException
Thrown when a requested resource is not found.

**Properties:**
- `Message` - Error message
- `ResourceType` - Type of resource (e.g., "Timezone")
- `ResourceId` - ID of the resource

**Usage:**
```csharp
throw new NotFoundException("Timezone", "Invalid Timezone");
```

## Error Response Format

All errors return a consistent JSON structure:

```json
{
  "error": "Error message",
  "statusCode": 400,
  "details": {
    "field": ["Error detail 1", "Error detail 2"]
  },
  "timestamp": "2025-12-31T12:00:00Z",
  "path": "/api/timezone/convert"
}
```

### Status Codes

- **400 Bad Request** - Validation errors, invalid input
- **404 Not Found** - Resource not found
- **500 Internal Server Error** - Unexpected server errors

## Global Exception Handler Middleware

The `ExceptionHandlerMiddleware` intercepts all unhandled exceptions and converts them to consistent error responses.

**Features:**
- Logs all exceptions
- Maps exception types to HTTP status codes
- Returns consistent error format
- Includes request path in response

**Registration:**
```csharp
app.UseCustomExceptionHandler(); // Must be first in pipeline
```

## TimezoneValidator

Static utility class for validation operations.

### Methods

#### IsValidTimezoneId(string? timezoneId)
Checks if a timezone ID exists.
```csharp
bool isValid = TimezoneValidator.IsValidTimezoneId("Pacific Standard Time");
```

#### ValidateTimezoneId(string? timezoneId, string parameterName)
Validates and throws ValidationException if invalid.
```csharp
TimezoneValidator.ValidateTimezoneId(timezoneId, "sourceTimezone");
```

#### IsValidDateTime(string? dateTimeString)
Checks if a string represents a valid datetime.
```csharp
bool isValid = TimezoneValidator.IsValidDateTime("2025-12-31T10:00:00");
```

#### ValidateDateTime(string? dateTimeString, string parameterName)
Validates datetime and throws ValidationException if invalid.

#### IsValidDate(string? dateString)
Checks if a string represents a valid date.

#### ValidateDate(string? dateString, string parameterName)
Validates date and throws ValidationException if invalid.

#### IsValidWorkHour(int hour)
Checks if hour is between 0-23.
```csharp
bool isValid = TimezoneValidator.IsValidWorkHour(9);
```

#### ValidateWorkHours(int startHour, int endHour)
Validates work hours range and throws ValidationException if invalid.
```csharp
TimezoneValidator.ValidateWorkHours(9, 17);
```

#### ValidateDateRange(DateOnly startDate, DateOnly endDate)
Validates that start date is before or equal to end date.
```csharp
TimezoneValidator.ValidateDateRange(startDate, endDate);
```

#### GetValidTimezoneIds()
Returns all valid timezone IDs.
```csharp
var timezones = TimezoneValidator.GetValidTimezoneIds();
```

## DataAnnotations

All request DTOs use DataAnnotations for validation:

### ConvertTimezoneRequest
```csharp
public record ConvertTimezoneRequest(
    [Required(ErrorMessage = "Source timezone is required")]
    [MinLength(1, ErrorMessage = "Source timezone cannot be empty")]
    string SourceTimezone,
    
    [Required(ErrorMessage = "Target timezone is required")]
    [MinLength(1, ErrorMessage = "Target timezone cannot be empty")]
    string TargetTimezone,
    
    [Required(ErrorMessage = "DateTime is required")]
    DateTime DateTime
);
```

### MeetingFinderRequest
```csharp
public record MeetingFinderRequest(
    [Required(ErrorMessage = "Timezones list is required")]
    [MinLength(1, ErrorMessage = "At least one timezone is required")]
    List<string> Timezones,
    
    [Required(ErrorMessage = "Work start hour is required")]
    [Range(0, 23, ErrorMessage = "Work start hour must be between 0 and 23")]
    int WorkStartHour,
    
    [Required(ErrorMessage = "Work end hour is required")]
    [Range(0, 23, ErrorMessage = "Work end hour must be between 0 and 23")]
    int WorkEndHour,
    
    [Required(ErrorMessage = "Date is required")]
    DateOnly Date
);
```

### BusinessDaysRequest
```csharp
public record BusinessDaysRequest(
    [Required(ErrorMessage = "Start date is required")]
    DateOnly StartDate,
    
    [Required(ErrorMessage = "End date is required")]
    DateOnly EndDate,
    
    [StringLength(2, MinimumLength = 2, ErrorMessage = "Country code must be 2 characters")]
    string CountryCode = "US"
);
```

## Validation Flow

1. **Request arrives** → DataAnnotations validate basic constraints
2. **Controller/Endpoint** → Calls service method
3. **Service layer** → Uses TimezoneValidator for business logic validation
4. **Validation fails** → Throws ValidationException/NotFoundException
5. **Middleware intercepts** → Converts to consistent error response
6. **Client receives** → Standardized error format

## Example Error Responses

### Invalid Timezone ID
```json
{
  "error": "Invalid timezone ID: 'Bad Timezone'",
  "statusCode": 400,
  "details": {
    "sourceTimezone": [
      "The timezone 'Bad Timezone' does not exist. Use a valid timezone identifier like 'Pacific Standard Time' or 'UTC'."
    ]
  },
  "timestamp": "2025-12-31T12:00:00Z",
  "path": "/api/timezone/convert"
}
```

### Invalid Work Hours
```json
{
  "error": "Invalid work hours",
  "statusCode": 400,
  "details": {
    "workStartHour": ["Work start hour must be between 0 and 23"],
    "workEndHour": ["Work end hour must be between 0 and 23"]
  },
  "timestamp": "2025-12-31T12:00:00Z",
  "path": "/api/timezone/meeting-finder"
}
```

### Invalid Date Range
```json
{
  "error": "Invalid date range",
  "statusCode": 400,
  "details": {
    "dateRange": ["Start date must be before or equal to end date"]
  },
  "timestamp": "2025-12-31T12:00:00Z",
  "path": "/api/timezone/business-days"
}
```

### Missing Required Field
```json
{
  "error": "One or more validation errors occurred",
  "statusCode": 400,
  "details": {
    "timezoneId": ["Timezone ID is required"]
  },
  "timestamp": "2025-12-31T12:00:00Z",
  "path": "/api/timezone/info"
}
```

## Testing Validation

Use the `validation-tests.http` file to test all validation scenarios:

```http
### Test invalid timezone
POST http://localhost:5000/api/timezone/convert
Content-Type: application/json

{
  "sourceTimezone": "Invalid Timezone",
  "targetTimezone": "Eastern Standard Time",
  "dateTime": "2025-12-31T10:00:00"
}
```

## Best Practices

1. **Always use TimezoneValidator** for timezone validation
2. **Throw ValidationException** for validation errors
3. **Throw NotFoundException** for missing resources
4. **Include field names** in validation error dictionaries
5. **Provide helpful error messages** to guide users
6. **Log all exceptions** for debugging
7. **Return consistent format** for all errors

## Integration with MCP

MCP tool execution also benefits from validation:

```json
POST /mcp/execute
{
  "tool": "convert_timezone",
  "parameters": {
    "sourceTimezone": "Invalid",
    "targetTimezone": "Eastern Standard Time",
    "dateTime": "2025-12-31T10:00:00"
  }
}

Response:
{
  "success": false,
  "error": "Invalid timezone ID: 'Invalid'"
}
```
