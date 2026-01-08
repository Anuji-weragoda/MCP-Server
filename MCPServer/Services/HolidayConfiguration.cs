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
        
        // Log startup message to verify the configuration is being loaded
        var holidaysJson = _configuration["HOLIDAYS"];
        if (string.IsNullOrEmpty(holidaysJson))
        {
            _logger.LogWarning("HOLIDAYS environment variable is NOT SET. Application will use default US federal holidays.");
        }
        else
        {
            _logger.LogInformation("HOLIDAYS environment variable is SET. Length: {Length} characters", holidaysJson.Length);
        }
    }

    /// <summary>
    /// Clears the cached holidays and forces a reload from configuration on next call.
    /// Useful for testing and dynamic configuration updates.
    /// </summary>
    public void ClearCache()
    {
        _cachedHolidays = null;
        _logger.LogInformation("Holiday cache cleared");
    }

    public List<Holiday> GetHolidays()
    {
        // Return cached holidays if already loaded
        if (_cachedHolidays != null)
            return _cachedHolidays;

        var holidaysJson = _configuration["HOLIDAYS"];
        
        if (string.IsNullOrEmpty(holidaysJson))
        {
            _logger.LogInformation("No HOLIDAYS environment variable found, using default US federal holidays");
            _cachedHolidays = GetDefaultUSFederalHolidays();
            return _cachedHolidays;
        }

        try
        {
            _logger.LogDebug("Raw HOLIDAYS environment variable: {HolidaysJson}", holidaysJson);
            
            var options = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            };

            var holidays = JsonSerializer.Deserialize<List<HolidayDto>>(holidaysJson, options);
            if (holidays == null || holidays.Count == 0)
            {
                _logger.LogWarning("HOLIDAYS environment variable is empty, using defaults");
                _cachedHolidays = GetDefaultUSFederalHolidays();
                return _cachedHolidays;
            }

            // Convert DTOs to Holiday records
            _cachedHolidays = holidays
                .Select(dto => new Holiday(
                    DateOnly.Parse(dto.Date),
                    dto.Name,
                    dto.CountryCode
                ))
                .OrderBy(h => h.Date)
                .ToList();

            _logger.LogInformation("Successfully loaded {Count} holidays from environment variable", _cachedHolidays.Count);
            _logger.LogDebug("Loaded holidays for countries: {Countries}", 
                string.Join(", ", _cachedHolidays.Select(h => h.CountryCode).Distinct()));
            return _cachedHolidays;
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "Failed to parse HOLIDAYS environment variable as JSON. Raw value: {RawValue}", holidaysJson);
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

        // Generate holidays for current year and next year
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

    private static DateOnly GetLastDayOfWeek(int year, int month, DayOfWeek dayOfWeek)
    {
        var date = new DateOnly(year, month, DateTime.DaysInMonth(year, month));

        while (date.DayOfWeek != dayOfWeek)
        {
            date = date.AddDays(-1);
        }

        return date;
    }

    // DTO for deserializing from environment variable
    private class HolidayDto
    {
        public string Date { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string CountryCode { get; set; } = "US";
    }
}