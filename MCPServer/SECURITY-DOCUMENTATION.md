# Security, Validation & Error Handling Documentation

## Overview
This document describes the comprehensive security, validation, and error handling implementation for the Time Zone Helper MCP Server API.

## 🔐 API Key Authentication

### Implementation
The API uses **X-API-Key** header-based authentication to secure all endpoints.

#### Configuration
API keys are configured in `appsettings.json` and `appsettings.Development.json`:

```json
{
  "ApiKeys": {
    "Keys": [
      "dev-api-key-12345",
      "test-api-key-67890"
    ]
  }
}
```

⚠️ **Security Note**: Change these keys in production! Use environment variables or secure key management systems.

#### Usage
Include the API key in every request header:

```http
POST /api/timezones/info
X-API-Key: dev-api-key-12345
Content-Type: application/json
```

### Protected Endpoints
All endpoints require authentication except:
- `GET /health` - Health check endpoint

### Authentication Responses

#### 401 Unauthorized - Missing API Key
```json
{
  "error": "Unauthorized",
  "message": "Valid API Key is required. Please provide X-API-Key header.",
  "statusCode": 401,
  "timestamp": "2026-01-02T10:30:00Z"
}
```

#### 401 Unauthorized - Invalid API Key
```json
{
  "error": "Unauthorized",
  "message": "Valid API Key is required. Please provide X-API-Key header.",
  "statusCode": 401,
  "timestamp": "2026-01-02T10:30:00Z"
}
```

---

## ✅ Input Validation

### Validation Strategy
The API uses a multi-layered validation approach:

1. **Data Annotations** - Declarative validation on DTOs
2. **Validation Filter** - Automatic model validation in endpoints
3. **Business Logic Validation** - Additional validation in services

### Data Annotations Used

#### Required Fields
```csharp
[Required(ErrorMessage = "Timezone ID is required")]
[MinLength(1, ErrorMessage = "Timezone ID cannot be empty")]
string TimezoneId
```

#### Range Validation
```csharp
[Range(0, 23, ErrorMessage = "Work start hour must be between 0 and 23")]
int WorkStartHour
```

#### String Length
```csharp
[StringLength(2, MinimumLength = 2, ErrorMessage = "Country code must be 2 characters")]
string CountryCode
```

#### Collections
```csharp
[Required(ErrorMessage = "Timezones list is required")]
[MinLength(1, ErrorMessage = "At least one timezone is required")]
List<string> Timezones
```

### Validation Error Response Format

#### 400 Bad Request - Validation Errors
```json
{
  "error": "Validation failed",
  "statusCode": 400,
  "validationErrors": [
    "Timezone ID is required",
    "Work start hour must be between 0 and 23"
  ],
  "timestamp": "2026-01-02T10:30:00Z"
}
```

### Validated DTOs

#### 1. TimezoneInfoRequest
- ✅ `TimezoneId`: Required, minimum length 1

#### 2. ConvertTimezoneRequest
- ✅ `SourceTimezone`: Required, minimum length 1
- ✅ `TargetTimezone`: Required, minimum length 1
- ✅ `DateTime`: Required

#### 3. CountdownRequest
- ✅ `TargetDateTime`: Required
- ✅ `SourceTimezone`: Required, minimum length 1

#### 4. MeetingFinderRequest
- ✅ `Timezones`: Required, minimum 1 item
- ✅ `WorkStartHour`: Required, range 0-23
- ✅ `WorkEndHour`: Required, range 0-23
- ✅ `Date`: Required

#### 5. BusinessDaysRequest
- ✅ `StartDate`: Required
- ✅ `EndDate`: Required
- ✅ `CountryCode`: 2 characters (optional, default: "US")
- ✅ Business validation: StartDate must be <= EndDate

---

## 🛡️ Error Handling

### Global Exception Handling Middleware
The API implements comprehensive exception handling via `ExceptionHandlerMiddleware`.

#### Exception Types Handled

1. **ValidationException** → 400 Bad Request
2. **NotFoundException** → 404 Not Found
3. **ArgumentException** → 400 Bad Request
4. **TimeZoneNotFoundException** → 400 Bad Request
5. **Generic Exception** → 500 Internal Server Error

### Error Response Format

All errors follow a consistent structure:

```json
{
  "error": "Error message",
  "statusCode": 400,
  "details": {
    "additional": "context"
  },
  "timestamp": "2026-01-02T10:30:00Z",
  "path": "/api/timezones/info"
}
```

### Error Status Codes

| Status Code | Meaning | When Used |
|------------|---------|-----------|
| 400 | Bad Request | Validation errors, invalid input, argument exceptions |
| 401 | Unauthorized | Missing or invalid API key |
| 403 | Forbidden | Valid API key but insufficient permissions |
| 404 | Not Found | Resource not found |
| 500 | Internal Server Error | Unexpected server errors |

### Example Error Scenarios

#### Invalid Timezone
```json
{
  "error": "Invalid timezone identifier",
  "statusCode": 400,
  "details": {
    "message": "The time zone ID 'Invalid/Timezone' was not found on the local computer."
  },
  "timestamp": "2026-01-02T10:30:00Z",
  "path": "/api/timezones/info"
}
```

#### Validation Error
```json
{
  "error": "Validation failed",
  "statusCode": 400,
  "validationErrors": [
    "Source timezone cannot be empty",
    "Target timezone is required"
  ],
  "timestamp": "2026-01-02T10:30:00Z"
}
```

#### Business Logic Error
```json
{
  "error": "StartDate must be before or equal to EndDate",
  "statusCode": 400,
  "timestamp": "2026-01-02T10:30:00Z"
}
```

---

## 🧪 Testing

### Test File
Comprehensive tests are available in `security-validation-tests.http`

### Test Categories

1. **Authentication Tests**
   - Missing API key (401)
   - Invalid API key (401)
   - Valid API key (200)

2. **Validation Tests**
   - Missing required fields (400)
   - Invalid ranges (400)
   - Empty strings (400)
   - Invalid business logic (400)

3. **Success Tests**
   - All endpoints with valid data and authentication (200)

### Running Tests

#### Using VS Code REST Client Extension
1. Open `security-validation-tests.http`
2. Click "Send Request" above each test
3. View responses inline

#### Using curl
```bash
# Test without API key (should fail)
curl -X POST http://localhost:5000/api/timezones/info \
  -H "Content-Type: application/json" \
  -d '{"timezoneId": "Pacific Standard Time"}'

# Test with API key (should succeed)
curl -X POST http://localhost:5000/api/timezones/info \
  -H "Content-Type: application/json" \
  -H "X-API-Key: dev-api-key-12345" \
  -d '{"timezoneId": "Pacific Standard Time"}'

# Test validation (should fail)
curl -X POST http://localhost:5000/api/timezones/info \
  -H "Content-Type: application/json" \
  -H "X-API-Key: dev-api-key-12345" \
  -d '{"timezoneId": ""}'
```

---

## 🏗️ Architecture

### Components

#### 1. Authentication Layer
- **ApiKeyAuthenticationHandler**: Validates X-API-Key header
- **ApiKeyAuthenticationOptions**: Stores valid API keys
- **ApiKeyAuthenticationExtensions**: Registration helper

#### 2. Validation Layer
- **Data Annotations**: Declarative validation on models
- **ValidationFilter**: Automatic validation execution
- **Custom Validators**: Business logic validation

#### 3. Error Handling Layer
- **ExceptionHandlerMiddleware**: Global exception interceptor
- **ErrorResponse**: Consistent error format
- **Custom Exceptions**: Domain-specific exceptions

### Middleware Pipeline Order
```
1. Exception Handler (First - catches all errors)
2. CORS
3. Authentication (Validates API key)
4. Authorization (Checks permissions)
5. HTTPS Redirection
6. Endpoints (With validation filters)
```

---

## 🔒 Security Best Practices

### ✅ Implemented
- ✅ API Key authentication on all endpoints
- ✅ Input validation on all request models
- ✅ Sanitized error messages (no stack traces in production)
- ✅ HTTPS redirection
- ✅ CORS configuration
- ✅ Comprehensive logging
- ✅ Rate limiting friendly (can be added)

### 🔧 Recommended for Production
- 🔧 Store API keys in environment variables or Azure Key Vault
- 🔧 Implement rate limiting per API key
- 🔧 Add request size limits
- 🔧 Enable detailed audit logging
- 🔧 Implement API key rotation mechanism
- 🔧 Add IP whitelisting for sensitive endpoints
- 🔧 Use HTTPS only in production

---

## 📝 Summary

### Task Completion Checklist

✅ **Input Validation**
- All DTOs have Data Annotations validation
- Automatic validation via ValidationFilter
- Business logic validation in services
- Consistent error response format

✅ **Error Handling**
- Global exception handling middleware
- Graceful handling of all exception types
- Consistent error response structure
- Proper HTTP status codes
- No sensitive information leakage

✅ **Security**
- API Key authentication implemented
- All endpoints protected (except health check)
- Configurable API keys via appsettings
- Proper 401/403 responses
- Secure error messages

---

## 📚 Additional Resources

### Related Files
- `MCPServer/Authentication/ApiKeyAuthenticationHandler.cs` - Authentication logic
- `MCPServer/Filters/ValidationFilter.cs` - Validation helper
- `MCPServer/Middleware/ExceptionHandlerMiddleware.cs` - Error handling
- `MCPServer/Exceptions/CustomExceptions.cs` - Custom exceptions
- `MCPServer/Models/*Dtos.cs` - Validated request/response models
- `security-validation-tests.http` - Comprehensive test suite

### API Documentation
For full API documentation including all endpoints, see:
- `VALIDATION-DOCUMENTATION.md`
- `MCP-DOCUMENTATION.md`
- Swagger UI at `http://localhost:5000` (when running)
