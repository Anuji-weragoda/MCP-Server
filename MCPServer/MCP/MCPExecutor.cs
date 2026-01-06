using System.Text.Json;
using MCPServer.Models;
using MCPServer.Services;

namespace MCPServer.MCP;

public class MCPExecutor
{
    private readonly ITimezoneService _timezoneService;

    public MCPExecutor(ITimezoneService timezoneService)
    {
        _timezoneService = timezoneService;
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
}
