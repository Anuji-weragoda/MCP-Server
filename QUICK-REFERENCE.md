# Quick Reference: Using the Secured API

## 🔑 Authentication

### Required Header
```
X-API-Key: dev-api-key-12345
```

### Development API Keys (from appsettings.Development.json)
- `dev-api-key-12345`
- `test-api-key-67890`

---

## 📝 Example Requests

### 1. Get Timezone Info
```http
POST http://localhost:5210/api/timezones/info
X-API-Key: dev-api-key-12345
Content-Type: application/json

{
  "timezoneId": "Pacific Standard Time"
}
```

### 2. Convert Timezone
```http
POST http://localhost:5210/api/timezones/convert
X-API-Key: dev-api-key-12345
Content-Type: application/json

{
  "sourceTimezone": "Pacific Standard Time",
  "targetTimezone": "Eastern Standard Time",
  "dateTime": "2026-01-15T10:00:00"
}
```

### 3. Calculate Countdown
```http
POST http://localhost:5210/api/timezones/countdown
X-API-Key: dev-api-key-12345
Content-Type: application/json

{
  "targetDateTime": "2026-12-31T23:59:59",
  "sourceTimezone": "Pacific Standard Time"
}
```

### 4. Find Meeting Times
```http
POST http://localhost:5210/api/timezones/meeting-finder
X-API-Key: dev-api-key-12345
Content-Type: application/json

{
  "timezones": ["Pacific Standard Time", "Eastern Standard Time"],
  "workStartHour": 9,
  "workEndHour": 17,
  "date": "2026-01-15"
}
```

### 5. Calculate Business Days
```http
POST http://localhost:5210/api/timezone/business-days
X-API-Key: dev-api-key-12345
Content-Type: application/json

{
  "startDate": "2026-01-01",
  "endDate": "2026-01-31",
  "countryCode": "US"
}
```

---

## 🚫 Error Examples

### Missing API Key (401)
```http
POST http://localhost:5210/api/timezones/info
Content-Type: application/json

{
  "timezoneId": "Pacific Standard Time"
}
```
**Response:**
```json
{
  "error": "Unauthorized",
  "message": "Valid API Key is required. Please provide X-API-Key header.",
  "statusCode": 401
}
```

### Invalid API Key (401)
```http
POST http://localhost:5210/api/timezones/info
X-API-Key: wrong-key
Content-Type: application/json

{
  "timezoneId": "Pacific Standard Time"
}
```

### Validation Error (400)
```http
POST http://localhost:5210/api/timezones/info
X-API-Key: dev-api-key-12345
Content-Type: application/json

{
  "timezoneId": ""
}
```
**Response:**
```json
{
  "error": "Validation failed",
  "statusCode": 400,
  "validationErrors": [
    "Timezone ID cannot be empty"
  ]
}
```

---

## 🧪 Testing

### Using VS Code REST Client
1. Open `MCPServer/security-validation-tests.http`
2. Click "Send Request" above any test
3. View response inline

### Using PowerShell
```powershell
# Run test suite
.\test-security.ps1

# Or individual curl-style test
Invoke-WebRequest -Uri "http://localhost:5210/api/timezones/info" `
  -Method POST `
  -Headers @{"X-API-Key" = "dev-api-key-12345"} `
  -ContentType "application/json" `
  -Body '{"timezoneId":"Pacific Standard Time"}'
```

### Using curl
```bash
# With API key
curl -X POST http://localhost:5210/api/timezones/info \
  -H "X-API-Key: dev-api-key-12345" \
  -H "Content-Type: application/json" \
  -d '{"timezoneId":"Pacific Standard Time"}'

# Without API key (should fail)
curl -X POST http://localhost:5210/api/timezones/info \
  -H "Content-Type: application/json" \
  -d '{"timezoneId":"Pacific Standard Time"}'
```

---

## 📚 Documentation Files

- **[SECURITY-DOCUMENTATION.md](MCPServer/SECURITY-DOCUMENTATION.md)** - Complete security docs
- **[TASK-COMPLETION-REPORT.md](TASK-COMPLETION-REPORT.md)** - Task completion summary
- **[security-validation-tests.http](MCPServer/security-validation-tests.http)** - Test suite

---

## 🚀 Running the Server

```powershell
cd C:\Users\AnujiWeragoda\Task02\MCPServer
dotnet run
```

Server will start at: **http://localhost:5210**

Swagger UI: **http://localhost:5210** (Development only)
