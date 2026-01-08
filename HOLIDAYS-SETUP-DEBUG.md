# Holidays Configuration Debugging Guide

## Issue
When adding holidays via Elastic Beanstalk environment properties, the `BusinessDays` endpoint returns an empty `holidays` array.

## Root Cause
The HOLIDAYS environment variable needs to be properly formatted as a JSON string in Elastic Beanstalk. Simple JSON arrays pasted into the environment may not be correctly escaped or recognized.

## Solution Steps

### 1. Format the Holidays JSON Correctly for Elastic Beanstalk

The JSON must be passed as a single-line string with proper escaping. Here's how to do it:

**Your holidays data:**
```json
[
  {"date":"2026-01-15","countryCode":"LK","name":"Thai Pongal"},
  {"date":"2026-02-04","countryCode":"LK","name":"Independence Day"},
  ...
]
```

**For Elastic Beanstalk, format it as:**
```
[{"date":"2026-01-15","countryCode":"LK","name":"Thai Pongal"},{"date":"2026-02-04","countryCode":"LK","name":"Independence Day"},...]
```

### 2. Setting Environment Variable in Elastic Beanstalk

#### Option A: AWS Console
1. Go to Elastic Beanstalk → Environment Configuration → Environment Properties
2. Name: `HOLIDAYS`
3. Value: Paste the minified JSON (single line, no extra spaces)
4. Click Apply

#### Option B: Using .ebextensions (Recommended for CI/CD)

Create a file: `.ebextensions/01_holidays.config`

```yaml
option_settings:
  aws:elasticbeanstalk:application:environment:
    HOLIDAYS: '[{"date":"2026-01-15","countryCode":"LK","name":"Thai Pongal"},{"date":"2026-02-04","countryCode":"LK","name":"Independence Day"},{"date":"2026-02-15","countryCode":"LK","name":"Maha Shivaratri"},{"date":"2026-03-02","countryCode":"LK","name":"Medin Poya"},{"date":"2026-03-21","countryCode":"LK","name":"Eid-ul-Fitr (Ramazan Festival Day)"},{"date":"2026-04-03","countryCode":"LK","name":"Good Friday"},{"date":"2026-04-13","countryCode":"LK","name":"Sinhala and Tamil New Year Eve"},{"date":"2026-04-14","countryCode":"LK","name":"Sinhala and Tamil New Year Day"},{"date":"2026-05-01","countryCode":"LK","name":"Vesak Poya & May Day"},{"date":"2026-05-02","countryCode":"LK","name":"Day Following Vesak Poya"},{"date":"2026-05-28","countryCode":"LK","name":"Eid al-Adha (Hajj Festival Day)"},{"date":"2026-05-30","countryCode":"LK","name":"Adhi Poson Poya"},{"date":"2026-06-29","countryCode":"LK","name":"Poson Poya"},{"date":"2026-07-29","countryCode":"LK","name":"Esala Poya"},{"date":"2026-08-26","countryCode":"LK","name":"Milad-un-Nabi"},{"date":"2026-08-27","countryCode":"LK","name":"Nikini Poya"},{"date":"2026-09-26","countryCode":"LK","name":"Binara Poya"},{"date":"2026-10-25","countryCode":"LK","name":"Vap Poya"},{"date":"2026-11-08","countryCode":"LK","name":"Deepavali"},{"date":"2026-11-24","countryCode":"LK","name":"Il Poya"},{"date":"2026-12-23","countryCode":"LK","name":"Unduvap Poya"},{"date":"2026-12-25","countryCode":"LK","name":"Christmas Day"}]'
```

### 3. Testing Locally First

Before deploying to Elastic Beanstalk, test locally:

#### In appsettings.Development.json or via environment:

**Option A: Set Environment Variable (Windows PowerShell)**
```powershell
$env:HOLIDAYS = '[{"date":"2026-01-15","countryCode":"LK","name":"Thai Pongal"},{"date":"2026-02-04","countryCode":"LK","name":"Independence Day"}]'
dotnet run
```

**Option B: In appsettings.Development.json**
```json
{
  "HOLIDAYS": "[{\"date\":\"2026-01-15\",\"countryCode\":\"LK\",\"name\":\"Thai Pongal\"},{\"date\":\"2026-02-04\",\"countryCode\":\"LK\",\"name\":\"Independence Day\"}]"
}
```

### 4. Testing the Endpoint

Once deployed or running locally, test with Postman:

**Request:**
```json
POST /api/business-days
{
  "startDate": "2026-01-01",
  "endDate": "2026-01-31",
  "countryCode": "LK"
}
```

**Expected Response:**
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

### 5. Debugging Steps

If you still don't see holidays:

1. **Check Application Logs:**
   - Go to Elastic Beanstalk → Logs → Request Latest Logs
   - Look for messages like:
     - `"Successfully loaded X holidays from environment variable"`
     - `"Failed to parse HOLIDAYS environment variable"`

2. **Verify Environment Variable:**
   - In EB console, check that HOLIDAYS is set
   - Copy the exact value and test JSON parsing locally

3. **Check Country Code:**
   - Ensure your request uses `"countryCode": "LK"` (case-sensitive comparison is case-insensitive in code)
   - Ensure holidays in JSON also have `"countryCode":"LK"`

4. **Check Date Format:**
   - Dates must be in ISO 8601 format: `YYYY-MM-DD`
   - Example: `"2026-01-15"` ✓ (correct)
   - Example: `"01/15/2026"` ✗ (wrong format)

### 6. Complete Sri Lanka Holidays for 2026

```json
[
  {"date":"2026-01-15","countryCode":"LK","name":"Thai Pongal"},
  {"date":"2026-02-04","countryCode":"LK","name":"Independence Day"},
  {"date":"2026-02-15","countryCode":"LK","name":"Maha Shivaratri"},
  {"date":"2026-03-02","countryCode":"LK","name":"Medin Poya"},
  {"date":"2026-03-21","countryCode":"LK","name":"Eid-ul-Fitr (Ramazan Festival Day)"},
  {"date":"2026-04-03","countryCode":"LK","name":"Good Friday"},
  {"date":"2026-04-13","countryCode":"LK","name":"Sinhala and Tamil New Year Eve"},
  {"date":"2026-04-14","countryCode":"LK","name":"Sinhala and Tamil New Year Day"},
  {"date":"2026-05-01","countryCode":"LK","name":"Vesak Poya & May Day"},
  {"date":"2026-05-02","countryCode":"LK","name":"Day Following Vesak Poya"},
  {"date":"2026-05-28","countryCode":"LK","name":"Eid al-Adha (Hajj Festival Day)"},
  {"date":"2026-05-30","countryCode":"LK","name":"Adhi Poson Poya"},
  {"date":"2026-06-29","countryCode":"LK","name":"Poson Poya"},
  {"date":"2026-07-29","countryCode":"LK","name":"Esala Poya"},
  {"date":"2026-08-26","countryCode":"LK","name":"Milad-un-Nabi"},
  {"date":"2026-08-27","countryCode":"LK","name":"Nikini Poya"},
  {"date":"2026-09-26","countryCode":"LK","name":"Binara Poya"},
  {"date":"2026-10-25","countryCode":"LK","name":"Vap Poya"},
  {"date":"2026-11-08","countryCode":"LK","name":"Deepavali"},
  {"date":"2026-11-24","countryCode":"LK","name":"Il Poya"},
  {"date":"2026-12-23","countryCode":"LK","name":"Unduvap Poya"},
  {"date":"2026-12-25","countryCode":"LK","name":"Christmas Day"}
]
```

## Verification Checklist

- [ ] HOLIDAYS environment variable is set in Elastic Beanstalk
- [ ] JSON is minified (single line, no extra spaces/newlines)
- [ ] All date formats are `YYYY-MM-DD`
- [ ] All countryCode values match your request's countryCode
- [ ] Application has been redeployed after setting environment variable
- [ ] Application logs show successful holiday loading
- [ ] API response includes holidays array with data

## Code Changes Made

Enhanced `HolidayConfiguration.cs` with:
- Better error logging (logs raw JSON on parse failure)
- Detailed success logging (logs number of holidays and countries)
- `ClearCache()` method to reload holidays without restart
- Exception handling for unexpected errors

These improvements help diagnose issues with environment variable loading.
