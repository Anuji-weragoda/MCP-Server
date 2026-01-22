using System.Text.Json;
using MCPServer.Models;
using MCPServer.Services;

namespace MCPServer.MCP;

public class MCPExecutor
{
    private readonly ITimezoneService _timezoneService;
    private readonly IAWSLambdaService _awsLambdaService;
    private readonly ILogger<MCPExecutor> _logger;

    public MCPExecutor(ITimezoneService timezoneService, IAWSLambdaService awsLambdaService, ILogger<MCPExecutor> logger)
    {
        _timezoneService = timezoneService;
        _awsLambdaService = awsLambdaService;
        _logger = logger;
    }

        public async Task<MCPExecuteResponse> ExecuteTool(string toolName, Dictionary<string, object> parameters)
    {
        try
        {
            var result = toolName switch
            {
                "list_timezones" => await ExecuteListTimezones(parameters),
                "get_timezone_info" => await ExecuteGetTimezoneInfo(parameters),
                "convert_timezone" => await ExecuteConvertTimezone(parameters),
                "find_meeting_windows" => await ExecuteFindMeetingWindows(parameters),
                "calculate_countdown" => await ExecuteCalculateCountdown(parameters),
                "calculate_business_days" => await ExecuteCalculateBusinessDays(parameters),
                "view_holidays" => await ExecuteViewHolidays(parameters),
                "update_holidays" => await ExecuteUpdateHolidays(parameters),
                _ => throw new ArgumentException($"Unknown tool: {toolName}")
            };

            return new MCPExecuteResponse
            {
                Success = true,
                Result = result
            };
        }
        catch (Exception ex)
        {
            return new MCPExecuteResponse
            {
                Success = false,
                Error = ex.Message
            };
        }
    }

    private Task<object> ExecuteListTimezones(Dictionary<string, object> parameters)
    {
        var search = parameters.ContainsKey("search") ? parameters["search"]?.ToString() : null;

        var timeZones = TimeZoneInfo.GetSystemTimeZones()
            .Select(tz => new
            {
                id = tz.Id,
                displayName = tz.DisplayName,
                standardName = tz.StandardName,
                baseUtcOffset = tz.BaseUtcOffset.ToString()
            });

        if (!string.IsNullOrWhiteSpace(search))
        {
            timeZones = timeZones.Where(tz =>
                tz.id.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                tz.displayName.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                tz.standardName.Contains(search, StringComparison.OrdinalIgnoreCase)
            );
        }

        var result = timeZones.ToList();
        return Task.FromResult<object>(new { count = result.Count, timezones = result });
    }

    private async Task<object> ExecuteGetTimezoneInfo(Dictionary<string, object> parameters)
    {
        if (!parameters.ContainsKey("timezoneId"))
            throw new ArgumentException("timezoneId is required");

        var timezoneId = parameters["timezoneId"]?.ToString() 
            ?? throw new ArgumentException("timezoneId cannot be null");

        var request = new TimezoneInfoRequest(timezoneId);
        var response = await _timezoneService.GetTimezoneInfo(request);
        return response;
    }

    private async Task<object> ExecuteConvertTimezone(Dictionary<string, object> parameters)
    {
        if (!parameters.ContainsKey("sourceTimezone"))
            throw new ArgumentException("sourceTimezone is required");
        if (!parameters.ContainsKey("targetTimezone"))
            throw new ArgumentException("targetTimezone is required");
        if (!parameters.ContainsKey("dateTime"))
            throw new ArgumentException("dateTime is required");

        var sourceTimezone = parameters["sourceTimezone"]?.ToString() 
            ?? throw new ArgumentException("sourceTimezone cannot be null");
        var targetTimezone = parameters["targetTimezone"]?.ToString() 
            ?? throw new ArgumentException("targetTimezone cannot be null");
        
        var dateTimeStr = parameters["dateTime"]?.ToString() 
            ?? throw new ArgumentException("dateTime cannot be null");
        
        if (!DateTime.TryParse(dateTimeStr, out var dateTime))
            throw new ArgumentException("Invalid dateTime format");

        var request = new ConvertTimezoneRequest(sourceTimezone, targetTimezone, dateTime);
        var response = await _timezoneService.ConvertTimezone(request);
        return response;
    }

    private async Task<object> ExecuteFindMeetingWindows(Dictionary<string, object> parameters)
    {
        if (!parameters.ContainsKey("participants"))
            throw new ArgumentException("participants is required");
        if (!parameters.ContainsKey("date"))
            throw new ArgumentException("date is required");

        var participantsObj = parameters["participants"] as JsonElement?;
        List<MeetingParticipant> participants;
        
        if (participantsObj.HasValue && participantsObj.Value.ValueKind == JsonValueKind.Array)
        {
            participants = participantsObj.Value.EnumerateArray()
                .Select(p => new MeetingParticipant(
                    p.GetProperty("timezoneId").GetString() ?? throw new ArgumentException("timezoneId is required"),
                    p.GetProperty("countryCode").GetString() ?? throw new ArgumentException("countryCode is required")
                ))
                .ToList();
        }
        else
        {
            throw new ArgumentException("participants must be an array");
        }

        var dateStr = parameters["date"]?.ToString() 
            ?? throw new ArgumentException("date cannot be null");
        
        if (!DateOnly.TryParse(dateStr, out var date))
            throw new ArgumentException("Invalid date format");

        int? customStartHour = null;
        int? customEndHour = null;
        
        if (parameters.ContainsKey("customStartHour"))
            customStartHour = Convert.ToInt32(parameters["customStartHour"]);
        
        if (parameters.ContainsKey("customEndHour"))
            customEndHour = Convert.ToInt32(parameters["customEndHour"]);

        var request = new MeetingFinderRequest(participants, date, customStartHour, customEndHour);
        var response = await _timezoneService.FindMeetingWindows(request);
        return response;
    }

    private async Task<object> ExecuteCalculateCountdown(Dictionary<string, object> parameters)
    {
        if (!parameters.ContainsKey("targetDateTime"))
            throw new ArgumentException("targetDateTime is required");
        if (!parameters.ContainsKey("sourceTimezone"))
            throw new ArgumentException("sourceTimezone is required");

        var targetDateTimeStr = parameters["targetDateTime"]?.ToString() 
            ?? throw new ArgumentException("targetDateTime cannot be null");
        var sourceTimezone = parameters["sourceTimezone"]?.ToString() 
            ?? throw new ArgumentException("sourceTimezone cannot be null");

        if (!DateTime.TryParse(targetDateTimeStr, out var targetDateTime))
            throw new ArgumentException("Invalid targetDateTime format");

        var request = new CountdownRequest(targetDateTime, sourceTimezone);
        var response = await _timezoneService.CalculateCountdown(request);
        return response;
    }

    private async Task<object> ExecuteCalculateBusinessDays(Dictionary<string, object> parameters)
    {
        if (!parameters.ContainsKey("startDate"))
            throw new ArgumentException("startDate is required");
        if (!parameters.ContainsKey("endDate"))
            throw new ArgumentException("endDate is required");

        var startDateStr = parameters["startDate"]?.ToString() 
            ?? throw new ArgumentException("startDate cannot be null");
        var endDateStr = parameters["endDate"]?.ToString() 
            ?? throw new ArgumentException("endDate cannot be null");

        if (!DateOnly.TryParse(startDateStr, out var startDate))
            throw new ArgumentException("Invalid startDate format");
        if (!DateOnly.TryParse(endDateStr, out var endDate))
            throw new ArgumentException("Invalid endDate format");

        var countryCode = parameters.ContainsKey("countryCode") 
            ? parameters["countryCode"]?.ToString() ?? "US" 
            : "US";

        var request = new BusinessDaysRequest(startDate, endDate, countryCode);
        var response = await _timezoneService.CalculateBusinessDays(request);
        return response;
    }

    private async Task<object> ExecuteViewHolidays(Dictionary<string, object> parameters)
    {
        var countryCode = parameters.ContainsKey("countryCode") 
            ? parameters["countryCode"]?.ToString() 
            : null;

        var holidays = await _awsLambdaService.GetCurrentHolidays(countryCode);
        
        _logger.LogInformation("ExecuteViewHolidays: Retrieved {Count} holidays for country filter '{Country}'", 
            holidays.Count, countryCode ?? "ALL");
        
        if (holidays.Count == 0)
        {
            return $"No holidays configured for {countryCode ?? "any country"}.\n\nUse the update_holidays tool to add custom holidays.";
        }
        
        // Group by month for better readability
        var groupedByMonth = holidays
            .GroupBy(h => new { h.Date.Year, h.Date.Month })
            .OrderBy(g => g.Key.Year).ThenBy(g => g.Key.Month);
        
        var output = new System.Text.StringBuilder();
        output.AppendLine($"Found {holidays.Count} holiday(s) for {countryCode ?? "all countries"}:\n");
        
        foreach (var monthGroup in groupedByMonth)
        {
            var monthName = new DateTime(monthGroup.Key.Year, monthGroup.Key.Month, 1).ToString("MMMM yyyy");
            output.AppendLine($" {monthName}:");
            
            foreach (var holiday in monthGroup.OrderBy(h => h.Date))
            {
                output.AppendLine($"   • {holiday.Date:MMM dd, yyyy} ({holiday.Date.DayOfWeek}) - {holiday.Name}");
            }
            output.AppendLine();
        }
        
        _logger.LogInformation("ExecuteViewHolidays: Returning {Count} holidays as formatted text", holidays.Count);
        
        return output.ToString().TrimEnd();
    }

    private async Task<object> ExecuteUpdateHolidays(Dictionary<string, object> parameters)
    {
        if (!parameters.ContainsKey("holidayRanges"))
            throw new ArgumentException($"holidayRanges object is required. Received parameters: {string.Join(", ", parameters.Keys)}");

        var rangesObj = parameters["holidayRanges"] as JsonElement?;
        if (!rangesObj.HasValue)
            throw new ArgumentException($"holidayRanges value is null or not a JsonElement. Type: {parameters["holidayRanges"]?.GetType().Name}");
        
        if (rangesObj.Value.ValueKind != JsonValueKind.Object)
            throw new ArgumentException($"holidayRanges must be an object with country codes as keys. Received ValueKind: {rangesObj.Value.ValueKind}");

        var holidayRanges = new Dictionary<string, List<HolidayRangeDto>>();

        foreach (var countryProperty in rangesObj.Value.EnumerateObject())
        {
            var countryCode = countryProperty.Name.ToUpper();
            var ranges = new List<HolidayRangeDto>();

            if (countryProperty.Value.ValueKind == JsonValueKind.Array)
            {
                foreach (var rangeElement in countryProperty.Value.EnumerateArray())
                {
                    var start = rangeElement.GetProperty("start").GetString();
                    var end = rangeElement.GetProperty("end").GetString();

                    if (string.IsNullOrEmpty(start) || string.IsNullOrEmpty(end))
                        throw new ArgumentException($"Each range for {countryCode} must have 'start' and 'end' properties");

                    ranges.Add(new HolidayRangeDto
                    {
                        Start = start,
                        End = end
                    });
                }
            }

            holidayRanges[countryCode] = ranges;
        }

        // Default to false (merge mode)
        var replace = parameters.ContainsKey("replace") ? Convert.ToBoolean(parameters["replace"]) : false;

        var success = await _awsLambdaService.UpdateHolidayRanges(holidayRanges, replace);

        var totalRanges = holidayRanges.Sum(kvp => kvp.Value.Count);
        var countries = string.Join(", ", holidayRanges.Keys);

        return new
        {
            success = success,
            countriesUpdated = holidayRanges.Count,
            totalRanges = totalRanges,
            countries = countries,
            mode = "append",
            message = $"Successfully appended/merged holiday ranges for {countries}. Total ranges: {totalRanges}. Lambda will restart in ~30 seconds to apply changes."
        };
    }
}
