using System.Text.Json;
using MCPServer.Models;

namespace MCPServer.Services;

public class HolidayConfiguration
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<HolidayConfiguration> _logger;
    private List<Holiday>? _cachedHolidays;

    public HolidayConfiguration(IConfiguration configuration, ILogger<HolidayConfiguration> logger)
    {
        _configuration = configuration;
        _logger = logger;
        
        var holidaysJson = GetHolidaysJson();
        if (string.IsNullOrEmpty(holidaysJson))
        {
            _logger.LogWarning("HOLIDAYS environment variable is NOT SET. Application will use default US federal holidays.");
        }
        else
        {
            _logger.LogInformation("HOLIDAYS environment variable is SET. Length: {Length} characters", holidaysJson.Length);
            _logger.LogInformation("First 100 chars: {Preview}", holidaysJson.Substring(0, Math.Min(100, holidaysJson.Length)));
        }
    }

    public void ClearCache()
    {
        _cachedHolidays = null;
        _logger.LogInformation("Holiday cache cleared");
    }

    /// <summary>
    /// Gets all holidays for a specific country code.
    /// </summary>
    public List<Holiday> GetHolidaysByCountry(string countryCode)
    {
        var allHolidays = GetHolidays();
        return allHolidays
            .Where(h => h.CountryCode.Equals(countryCode, StringComparison.OrdinalIgnoreCase))
            .OrderBy(h => h.Date)
            .ToList();
    }

    private string? GetHolidaysJson()
    {
        return _configuration["HOLIDAYS"] 
            ?? _configuration["Holidays"] 
            ?? Environment.GetEnvironmentVariable("HOLIDAYS")
            ?? Environment.GetEnvironmentVariable("Holidays");
    }

    public List<Holiday> GetHolidays()
    {
        if (_cachedHolidays != null)
        {
            _logger.LogDebug("Returning cached holidays. Count: {Count}", _cachedHolidays.Count);
            return _cachedHolidays;
        }

        var holidaysJson = GetHolidaysJson();
        
        if (string.IsNullOrEmpty(holidaysJson))
        {
            _logger.LogInformation("No HOLIDAYS environment variable found, using default US federal holidays");
            _cachedHolidays = GetDefaultUSFederalHolidays();
            return _cachedHolidays;
        }

        try
        {
            _logger.LogDebug("Attempting to parse HOLIDAYS JSON. Length: {Length}", holidaysJson.Length);
            
            // Strip 'export HOLIDAYS=' prefix if present (handles EB environment variable format issues)
            var jsonToParse = holidaysJson;
            if (jsonToParse.StartsWith("export HOLIDAYS='", StringComparison.OrdinalIgnoreCase))
            {
                jsonToParse = jsonToParse.Substring("export HOLIDAYS='".Length);
                if (jsonToParse.EndsWith("'"))
                {
                    jsonToParse = jsonToParse.Substring(0, jsonToParse.Length - 1);
                }
                _logger.LogInformation("Stripped 'export HOLIDAYS=' prefix from environment variable");
            }
            
            var options = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true,
                Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() }
            };

            // Try to parse as old format first (array of holiday objects)
            var oldFormatHolidays = TryParseOldFormat(jsonToParse, options);
            if (oldFormatHolidays != null)
            {
                _cachedHolidays = oldFormatHolidays;
            }
            else
            {
                // Try to parse as new format (object with country codes as keys)
                var newFormatHolidays = TryParseNewFormat(jsonToParse, options);
                if (newFormatHolidays != null)
                {
                    _cachedHolidays = newFormatHolidays;
                }
                else
                {
                    _logger.LogWarning("HOLIDAYS environment variable format not recognized, using defaults");
                    _cachedHolidays = GetDefaultUSFederalHolidays();
                    return _cachedHolidays;
                }
            }

            _logger.LogInformation("Successfully loaded {Total} holidays", _cachedHolidays.Count);
            _logger.LogInformation("Loaded holidays for countries: {Countries}", 
                string.Join(", ", _cachedHolidays.Select(h => h.CountryCode).Distinct()));
            
            var sampleHolidays = _cachedHolidays.Take(3).Select(h => 
                $"{h.Date:yyyy-MM-dd} {h.Name} ({h.CountryCode})");
            _logger.LogInformation("Sample holidays: {Samples}", string.Join("; ", sampleHolidays));
            
            return _cachedHolidays;
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "Failed to parse HOLIDAYS environment variable as JSON. First 500 chars: {Preview}", 
                holidaysJson.Substring(0, Math.Min(500, holidaysJson.Length)));
            _cachedHolidays = GetDefaultUSFederalHolidays();
            return _cachedHolidays;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error loading holidays, using defaults");
            _cachedHolidays = GetDefaultUSFederalHolidays();
            return _cachedHolidays;
        }
    }

    
    private static List<Holiday> GetDefaultUSFederalHolidays()
    {
        var currentYear = DateTime.Now.Year;
        var holidays = new List<Holiday>();

        for (int year = currentYear; year <= currentYear + 1; year++)
        {
            holidays.AddRange(new[]
            {
                new Holiday(new DateOnly(year, 1, 1), "New Year's Day", "US"),
                new Holiday(GetNthDayOfWeek(year, 1, DayOfWeek.Monday, 3), "Martin Luther King Jr. Day", "US"),
                new Holiday(GetNthDayOfWeek(year, 2, DayOfWeek.Monday, 3), "Presidents' Day", "US"),
                new Holiday(GetLastDayOfWeek(year, 5, DayOfWeek.Monday), "Memorial Day", "US"),
                new Holiday(new DateOnly(year, 6, 19), "Juneteenth", "US"),
                new Holiday(new DateOnly(year, 7, 4), "Independence Day", "US"),
                new Holiday(GetNthDayOfWeek(year, 9, DayOfWeek.Monday, 1), "Labor Day", "US"),
                new Holiday(GetNthDayOfWeek(year, 10, DayOfWeek.Monday, 2), "Columbus Day", "US"),
                new Holiday(new DateOnly(year, 11, 11), "Veterans Day", "US"),
                new Holiday(GetNthDayOfWeek(year, 11, DayOfWeek.Thursday, 4), "Thanksgiving", "US"),
                new Holiday(new DateOnly(year, 12, 25), "Christmas", "US")
            });
        }

        return holidays.OrderBy(h => h.Date).ToList();
    }

    private static DateOnly GetNthDayOfWeek(int year, int month, DayOfWeek dayOfWeek, int occurrence)
    {
        var date = new DateOnly(year, month, 1);
        var count = 0;

        while (date.Month == month)
        {
            if (date.DayOfWeek == dayOfWeek)
            {
                count++;
                if (count == occurrence)
                    return date;
            }
            date = date.AddDays(1);
        }

        throw new ArgumentException($"Could not find {occurrence}th {dayOfWeek} in {month}/{year}");
    }

    /// <summary>
    /// Attempts to parse old format (array of holiday objects with date, name, countryCode, type)
    /// </summary>
    private List<Holiday>? TryParseOldFormat(string jsonToParse, JsonSerializerOptions options)
    {
        try
        {
            var holidays = JsonSerializer.Deserialize<List<HolidayDto>>(jsonToParse, options);
            if (holidays != null && holidays.Count > 0 && holidays[0].Date != null)
            {
                _logger.LogInformation("Detected old holiday format (array with dates)");
                return holidays
                    .Where(dto => !string.IsNullOrEmpty(dto.Date) && !string.IsNullOrEmpty(dto.Name))
                    .Select(dto => new Holiday(
                        DateOnly.Parse(dto.Date!),
                        dto.Name!,
                        dto.CountryCode ?? "US"
                    ))
                    .OrderBy(h => h.Date)
                    .ToList();
            }
        }
        catch
        {
            // Old format parsing failed, will try new format
        }
        
        return null;
    }

    /// <summary>
    /// Attempts to parse new format (object with country codes as keys and arrays of date ranges)
    /// Example: { "UK": [{ "start": "2022-12-25T05:00+13:00", "end": "2022-12-28T18:00+13:00" }], ... }
    /// </summary>
    private List<Holiday>? TryParseNewFormat(string jsonToParse, JsonSerializerOptions options)
    {
        try
        {
            using (var doc = JsonDocument.Parse(jsonToParse))
            {
                if (doc.RootElement.ValueKind != JsonValueKind.Object)
                {
                    return null;
                }

                _logger.LogInformation("Detected new holiday format (object with country codes)");
                var holidays = new List<Holiday>();

                foreach (var property in doc.RootElement.EnumerateObject())
                {
                    var countryCode = property.Name.ToUpper();
                    
                    if (property.Value.ValueKind == JsonValueKind.Array)
                    {
                        foreach (var element in property.Value.EnumerateArray())
                        {
                            // Support both lowercase (start/end) and PascalCase (Start/End) property names
                            var hasStart = element.TryGetProperty("start", out var startElement) || 
                                          element.TryGetProperty("Start", out startElement);
                            var hasEnd = element.TryGetProperty("end", out var endElement) || 
                                        element.TryGetProperty("End", out endElement);
                            
                            if (hasStart && hasEnd)
                            {
                                try
                                {
                                    var startStr = startElement.GetString();
                                    var endStr = endElement.GetString();
                                    
                                    if (string.IsNullOrEmpty(startStr) || string.IsNullOrEmpty(endStr))
                                        continue;

                                    // Parse datetime with timezone
                                    var startTime = ParseDateTimeWithTimezone(startStr);
                                    var endTime = ParseDateTimeWithTimezone(endStr);

                                    // Generate holidays for each day in the range (inclusive of both start and end dates)
                                    var startDate = DateOnly.FromDateTime(startTime.Date);
                                    var endDate = DateOnly.FromDateTime(endTime.Date);
                                    var currentDate = startDate;
                                    
                                    while (currentDate <= endDate)
                                    {
                                        var name = $"{countryCode} Holiday";
                                        holidays.Add(new Holiday(
                                            currentDate,
                                            name,
                                            countryCode
                                        ));
                                        currentDate = currentDate.AddDays(1);
                                    }
                                }
                                catch (Exception ex)
                                {
                                    _logger.LogWarning(ex, "Failed to parse holiday range for country {Country}", countryCode);
                                }
                            }
                        }
                    }
                }

                if (holidays.Count > 0)
                {
                    return holidays.OrderBy(h => h.Date).ThenBy(h => h.CountryCode).ToList();
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to parse new holiday format");
        }
        
        return null;
    }

    /// <summary>
    /// Parses a datetime string with timezone information
    /// Supports formats like: 2022-12-25T05:00+13:00, 2022-12-25T05:00Z, 2022-12-25T05:00
    /// </summary>
    private DateTime ParseDateTimeWithTimezone(string dateTimeStr)
    {
        // Try to parse with timezone offset
        if (DateTime.TryParseExact(dateTimeStr, 
            new[] { "yyyy-MM-ddTHH:mm+HH:mm", "yyyy-MM-ddTHH:mm-HH:mm", "O" },
            System.Globalization.CultureInfo.InvariantCulture,
            System.Globalization.DateTimeStyles.RoundtripKind,
            out var result))
        {
            return result;
        }

        // Fallback to general parsing
        return DateTime.Parse(dateTimeStr, System.Globalization.CultureInfo.InvariantCulture);
    }

    private static DateOnly GetLastDayOfWeek(int year, int month, DayOfWeek dayOfWeek)
    {
        var date = new DateOnly(year, month, DateTime.DaysInMonth(year, month));

        while (date.DayOfWeek != dayOfWeek)
        {
            date = date.AddDays(-1);
        }

        return date;
    }

    /// <summary>
    /// Represents a holiday period with start and end times
    /// </summary>
    private class HolidayRange
    {
        public DateTime? Start { get; set; }
        public DateTime? End { get; set; }
    }

    /// <summary>
    /// Supports both old format (flat array) and new format (grouped by country with date ranges)
    /// </summary>
    private class HolidayDto
    {
        // Old format fields
        [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
        public string? Date { get; set; }
        
        [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
        public string? Name { get; set; }
        
        [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
        public string? CountryCode { get; set; }
    }

    /// <summary>
    /// Represents the new holiday format with country code as key and array of date ranges as value
    /// </summary>
    private class CountryHolidayRange
    {
        public DateTime Start { get; set; }
        public DateTime End { get; set; }
    }
}