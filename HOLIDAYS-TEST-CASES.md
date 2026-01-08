# Test Business Days with Sri Lanka Holidays

## Prerequisites
- Ensure the MCP Server is running locally
- API Key authentication should use: `dev-api-key-12345`

## Test 1: January 2026 - Should find Thai Pongal holiday on Jan 15

### Request
```http
POST http://localhost:5000/api/business-days HTTP/1.1
Content-Type: application/json
Authorization: Bearer dev-api-key-12345

{
  "startDate": "2026-01-01",
  "endDate": "2026-01-31",
  "countryCode": "LK"
}
```

### Expected Response
```json
{
  "businessDays": 21,
  "totalDays": 31,
  "holidays": [
    {
      "date": "2026-01-15",
      "name": "Thai Pongal",
      "countryCode": "LK"
    }
  ]
}
```

---

## Test 2: May 2026 - Should find 2 holidays (Vesak Poya)

### Request
```http
POST http://localhost:5000/api/business-days HTTP/1.1
Content-Type: application/json
Authorization: Bearer dev-api-key-12345

{
  "startDate": "2026-05-01",
  "endDate": "2026-05-31",
  "countryCode": "LK"
}
```

### Expected Response
```json
{
  "businessDays": 19,
  "totalDays": 31,
  "holidays": [
    {
      "date": "2026-05-01",
      "name": "Vesak Poya & May Day",
      "countryCode": "LK"
    },
    {
      "date": "2026-05-02",
      "name": "Day Following Vesak Poya",
      "countryCode": "LK"
    }
  ]
}
```

---

## Test 3: Entire Year 2026

### Request
```http
POST http://localhost:5000/api/business-days HTTP/1.1
Content-Type: application/json
Authorization: Bearer dev-api-key-12345

{
  "startDate": "2026-01-01",
  "endDate": "2026-12-31",
  "countryCode": "LK"
}
```

### Expected Response
```json
{
  "businessDays": 334,
  "totalDays": 365,
  "holidays": [
    {
      "date": "2026-01-15",
      "name": "Thai Pongal",
      "countryCode": "LK"
    },
    {
      "date": "2026-02-04",
      "name": "Independence Day",
      "countryCode": "LK"
    },
    ...
    (22 total holidays)
  ]
}
```

---

## Debugging Commands

### Using PowerShell to verify environment variable is set

```powershell
# Set for current session
$env:HOLIDAYS = '[{"date":"2026-01-15","countryCode":"LK","name":"Thai Pongal"}]'

# Verify it's set
Write-Host $env:HOLIDAYS

# Run the application
dotnet run
```

### Using curl to test API

```bash
curl -X POST http://localhost:5000/api/business-days \
  -H "Content-Type: application/json" \
  -H "Authorization: Bearer dev-api-key-12345" \
  -d '{
    "startDate": "2026-01-01",
    "endDate": "2026-01-31",
    "countryCode": "LK"
  }'
```

---

## Troubleshooting

### If holidays array is empty:

1. **Check application logs** for error messages:
   - `"Successfully loaded X holidays from environment variable"` - OK
   - `"Failed to parse HOLIDAYS environment variable"` - JSON format issue
   - `"No HOLIDAYS environment variable found"` - Variable not set

2. **Verify JSON format:**
   ```powershell
   # Test JSON parsing
   $json = '[{"date":"2026-01-15","countryCode":"LK","name":"Thai Pongal"}]'
   [System.Text.Json.JsonSerializer]::Deserialize($json, [System.Collections.Generic.List[object]])
   ```

3. **Verify country code matching:**
   - Request: `"countryCode": "LK"`
   - Holidays: Must have `"countryCode":"LK"` (case-insensitive comparison in code)

4. **Check date parsing:**
   - Dates must be ISO 8601 format: `YYYY-MM-DD`
   - Example: `"2026-01-15"` ✓ (correct)

---

## Notes

- The application caches holidays on first load
- To refresh without restarting in development, there's a `ClearCache()` method available
- For production (Elastic Beanstalk), redeploy after updating environment variables
- All Sri Lanka (LK) holidays are included for 2026
