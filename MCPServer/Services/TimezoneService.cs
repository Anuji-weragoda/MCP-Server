using MCPServer.Models;
using MCPServer.Exceptions;
using MCPServer.Validation;

namespace MCPServer.Services;

public class TimezoneService : ITimezoneService
{
    private static readonly HashSet<string> ValidTimezoneIds;
    private readonly HolidayConfiguration _holidayConfiguration;

    static TimezoneService()
    {
        // Cache all valid timezone IDs for performance
        ValidTimezoneIds = TimeZoneInfo.GetSystemTimeZones()
            .Select(tz => tz.Id)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
    }

    // Constructor with dependency injection
    public TimezoneService(HolidayConfiguration holidayConfiguration)
    {
        _holidayConfiguration = holidayConfiguration;
    }

    /// <inheritdoc/>
    public Task<ConvertTimezoneResponse> ConvertTimezone(ConvertTimezoneRequest request)
    {
        // Validate timezone IDs
        TimezoneValidator.ValidateTimezoneId(request.SourceTimezone, nameof(request.SourceTimezone));
        TimezoneValidator.ValidateTimezoneId(request.TargetTimezone, nameof(request.TargetTimezone));

        var sourceTimeZone = TimeZoneInfo.FindSystemTimeZoneById(request.SourceTimezone);
        var targetTimeZone = TimeZoneInfo.FindSystemTimeZoneById(request.TargetTimezone);

        // Convert the datetime from source timezone to target timezone
        var convertedDateTime = TimeZoneInfo.ConvertTime(request.DateTime, sourceTimeZone, targetTimeZone);

        // Get UTC offsets at the specific datetime (handles DST)
        var sourceOffset = sourceTimeZone.GetUtcOffset(request.DateTime);
        var targetOffset = targetTimeZone.GetUtcOffset(convertedDateTime);

        // Check if DST is active in target timezone
        var isDST = targetTimeZone.IsDaylightSavingTime(convertedDateTime);

        var response = new ConvertTimezoneResponse(
            convertedDateTime,
            FormatOffset(sourceOffset),
            FormatOffset(targetOffset),
            isDST
        );

        return Task.FromResult(response);
    }

    /// <inheritdoc/>
    public Task<TimezoneInfoResponse> GetTimezoneInfo(TimezoneInfoRequest request)
    {
        // Validate timezone ID
        TimezoneValidator.ValidateTimezoneId(request.TimezoneId, nameof(request.TimezoneId));

        var timeZone = TimeZoneInfo.FindSystemTimeZoneById(request.TimezoneId);
        var currentUtcTime = DateTime.UtcNow;
        var currentLocalTime = TimeZoneInfo.ConvertTimeFromUtc(currentUtcTime, timeZone);

        var utcOffset = timeZone.GetUtcOffset(currentLocalTime);
        var isDST = timeZone.IsDaylightSavingTime(currentLocalTime);

        var response = new TimezoneInfoResponse(
            timeZone.Id,
            timeZone.DisplayName,
            currentLocalTime,
            FormatOffset(utcOffset),
            isDST,
            timeZone.StandardName,
            timeZone.DaylightName
        );

        return Task.FromResult(response);
    }

    /// <inheritdoc/>
    public Task<MeetingFinderResponse> FindMeetingWindows(MeetingFinderRequest request)
    {
        // Validate all timezone IDs
        foreach (var participant in request.Participants)
        {
            TimezoneValidator.ValidateTimezoneId(participant.TimezoneId, "participant.TimezoneId");
        }

        // Check if the date is a holiday for ANY participant's country
        var holidayWarnings = new List<string>();
        foreach (var participant in request.Participants)
        {
            var holidays = _holidayConfiguration.GetHolidaysByCountry(participant.CountryCode);
            var dateOnlyToCheck = request.Date;
            var holidayOnDate = holidays.FirstOrDefault(h => h.Date == dateOnlyToCheck);
            
            if (holidayOnDate != null)
            {
                holidayWarnings.Add($"{participant.CountryCode}: {holidayOnDate.Name} ({holidayOnDate.Date:yyyy-MM-dd})");
            }
        }

        var utcWorkHours = new List<(DateTime Start, DateTime End)>();
        var timeZoneInfoList = new List<TimeZoneInfo>();
        var timezoneIds = new List<string>();

        foreach (var participant in request.Participants)
        {
            var tz = TimeZoneInfo.FindSystemTimeZoneById(participant.TimezoneId);
            timeZoneInfoList.Add(tz);
            timezoneIds.Add(participant.TimezoneId);

            // Get country-specific work hours or use custom hours
            int startHour, endHour;
            if (request.CustomStartHour.HasValue && request.CustomEndHour.HasValue)
            {
                startHour = request.CustomStartHour.Value;
                endHour = request.CustomEndHour.Value;
                TimezoneValidator.ValidateWorkHours(startHour, endHour);
            }
            else
            {
                var workConfig = CountryWorkHours.GetWorkHours(participant.CountryCode);
                startHour = workConfig.StartHour;
                endHour = workConfig.EndHour;

                // Check if the date falls on a work day for this country
                var dayOfWeek = (int)request.Date.DayOfWeek;
                if (!workConfig.WorkDays.Contains(dayOfWeek))
                {
                    // Not a work day for this participant - skip or use weekend hours (0-0)
                    continue;
                }
            }

            var localDate = request.Date.ToDateTime(TimeOnly.MinValue);
            var workStart = localDate.AddHours(startHour);
            var workEnd = localDate.AddHours(endHour);

            var utcStart = TimeZoneInfo.ConvertTimeToUtc(workStart, tz);
            var utcEnd = TimeZoneInfo.ConvertTimeToUtc(workEnd, tz);

            utcWorkHours.Add((utcStart, utcEnd));
        }

        // Find intersection of all work hour ranges
        var overlappingSlots = FindTimeIntersections(utcWorkHours);

        // Generate suggested meeting times
        var suggestedTimes = GenerateSuggestedMeetingTimes(overlappingSlots, timeZoneInfoList, timezoneIds);

        var response = new MeetingFinderResponse(
            overlappingSlots, 
            suggestedTimes,
            holidayWarnings.Count > 0 ? holidayWarnings : null
        );

        return Task.FromResult(response);
    }

    /// <inheritdoc/>
    public Task<CountdownResponse> CalculateCountdown(CountdownRequest request)
    {
        // Validate timezone ID
        TimezoneValidator.ValidateTimezoneId(request.SourceTimezone, nameof(request.SourceTimezone));

        var timeZone = TimeZoneInfo.FindSystemTimeZoneById(request.SourceTimezone);

        // Convert target datetime to UTC
        var targetUtc = TimeZoneInfo.ConvertTimeToUtc(request.TargetDateTime, timeZone);
        var currentUtc = DateTime.UtcNow;
        
        // Calculate time difference
        var timeSpan = targetUtc - currentUtc;
        var isPast = timeSpan.TotalSeconds < 0;

        // Get absolute values
        var absTimeSpan = timeSpan.Duration();

        var days = absTimeSpan.Days;
        var hours = absTimeSpan.Hours;
        var minutes = absTimeSpan.Minutes;
        var seconds = absTimeSpan.Seconds;
        var totalSeconds = (long)timeSpan.TotalSeconds;

        var response = new CountdownResponse(
            days,
            hours,
            minutes,
            seconds,
            totalSeconds,
            isPast
        );

        return Task.FromResult(response);
    }

    /// <inheritdoc/>
    public Task<BusinessDaysResponse> CalculateBusinessDays(BusinessDaysRequest request)
    {
        // Validate date range
        TimezoneValidator.ValidateDateRange(request.StartDate, request.EndDate);

        // Get all holidays for the country
        var allHolidays = _holidayConfiguration.GetHolidaysByCountry(request.CountryCode);
        
        // Filter by date range
        var holidays = allHolidays
            .Where(h => h.Date >= request.StartDate && h.Date <= request.EndDate)
            .OrderBy(h => h.Date)
            .ToList();

        // All holidays should be excluded from business days
        var holidayDates = holidays.Select(h => h.Date).ToHashSet();

        var businessDays = 0;
        var currentDate = request.StartDate;

        while (currentDate <= request.EndDate)
        {
            var dayOfWeek = currentDate.DayOfWeek;

            // Check if it's a weekday and not a holiday
            if (dayOfWeek != DayOfWeek.Saturday &&
                dayOfWeek != DayOfWeek.Sunday &&
                !holidayDates.Contains(currentDate))
            {
                businessDays++;
            }

            currentDate = currentDate.AddDays(1);
        }

        var totalDays = request.EndDate.DayNumber - request.StartDate.DayNumber + 1;

        var response = new BusinessDaysResponse(
            businessDays,
            totalDays,
            holidays
        );

        return Task.FromResult(response);
    }

    /// <inheritdoc/>
    public bool IsValidTimezoneId(string timezoneId)
    {
        return TimezoneValidator.IsValidTimezoneId(timezoneId);
    }

    /// <inheritdoc/>
    public IReadOnlyCollection<string> GetAllTimezoneIds()
    {
        return TimezoneValidator.GetValidTimezoneIds();
    }

    #region Private Helper Methods

    private static string FormatOffset(TimeSpan offset)
    {
        var sign = offset < TimeSpan.Zero ? "-" : "+";
        var abs = offset.Duration();
        return $"{sign}{abs.Hours:D2}:{abs.Minutes:D2}";
    }

    private static List<TimeSlot> FindTimeIntersections(List<(DateTime Start, DateTime End)> ranges)
    {
        if (ranges.Count == 0)
            return new List<TimeSlot>();

        // Sort by start time
        var sorted = ranges.OrderBy(r => r.Start).ToList();

        // Find the latest start time and earliest end time
        var latestStart = sorted.Max(r => r.Start);
        var earliestEnd = sorted.Min(r => r.End);

        // If there's an overlap, return it
        if (latestStart < earliestEnd)
        {
            return new List<TimeSlot> { new TimeSlot(latestStart, earliestEnd) };
        }

        return new List<TimeSlot>();
    }

    private static List<SuggestedMeetingTime> GenerateSuggestedMeetingTimes(
        List<TimeSlot> overlappingSlots,
        List<TimeZoneInfo> timeZones,
        List<string> timezoneIds)
    {
        var suggestedTimes = new List<SuggestedMeetingTime>();

        foreach (var slot in overlappingSlots)
        {
            // Suggest meetings at the start of each hour within the slot
            var currentTime = new DateTime(
                slot.StartTime.Year,
                slot.StartTime.Month,
                slot.StartTime.Day,
                slot.StartTime.Hour,
                0, 0, DateTimeKind.Utc);

            if (currentTime < slot.StartTime)
                currentTime = currentTime.AddHours(1);

            while (currentTime.AddHours(1) <= slot.EndTime)
            {
                var localTimes = new Dictionary<string, MeetingTimeDetail>();

                for (int i = 0; i < timeZones.Count; i++)
                {
                    var tz = timeZones[i];
                    var localTime = TimeZoneInfo.ConvertTimeFromUtc(currentTime, tz);

                    localTimes[timezoneIds[i]] = new MeetingTimeDetail(
                        localTime,
                        tz.Id,
                        tz.DisplayName
                    );
                }

                suggestedTimes.Add(new SuggestedMeetingTime(
                    currentTime,
                    localTimes,
                    60 // 60 minutes default duration
                ));

                currentTime = currentTime.AddHours(1);
            }
        }

        return suggestedTimes;
    }

    #endregion
}

#region Country Work Hours Configuration

internal static class CountryWorkHours
{
    private static readonly Dictionary<string, WorkHourConfig> CountryConfigs = new()
    {
        ["US"] = new WorkHourConfig { StartHour = 9, EndHour = 17, WorkDays = new[] { 1, 2, 3, 4, 5 } },
        ["UK"] = new WorkHourConfig { StartHour = 9, EndHour = 17, WorkDays = new[] { 1, 2, 3, 4, 5 } },
        ["IN"] = new WorkHourConfig { StartHour = 9, EndHour = 18, WorkDays = new[] { 1, 2, 3, 4, 5 } },
        ["JP"] = new WorkHourConfig { StartHour = 9, EndHour = 18, WorkDays = new[] { 1, 2, 3, 4, 5 } },
        ["CN"] = new WorkHourConfig { StartHour = 9, EndHour = 18, WorkDays = new[] { 1, 2, 3, 4, 5 } },
        ["AU"] = new WorkHourConfig { StartHour = 9, EndHour = 17, WorkDays = new[] { 1, 2, 3, 4, 5 } },
        ["DE"] = new WorkHourConfig { StartHour = 8, EndHour = 16, WorkDays = new[] { 1, 2, 3, 4, 5 } },
        ["FR"] = new WorkHourConfig { StartHour = 9, EndHour = 17, WorkDays = new[] { 1, 2, 3, 4, 5 } },
        ["BR"] = new WorkHourConfig { StartHour = 9, EndHour = 18, WorkDays = new[] { 1, 2, 3, 4, 5 } },
        ["AE"] = new WorkHourConfig { StartHour = 9, EndHour = 17, WorkDays = new[] { 0, 1, 2, 3, 4 } },
        ["SA"] = new WorkHourConfig { StartHour = 9, EndHour = 17, WorkDays = new[] { 0, 1, 2, 3, 4 } },
        ["CA"] = new WorkHourConfig { StartHour = 9, EndHour = 17, WorkDays = new[] { 1, 2, 3, 4, 5 } },
        ["MX"] = new WorkHourConfig { StartHour = 9, EndHour = 18, WorkDays = new[] { 1, 2, 3, 4, 5 } },
        ["SG"] = new WorkHourConfig { StartHour = 9, EndHour = 18, WorkDays = new[] { 1, 2, 3, 4, 5 } },
        ["NZ"] = new WorkHourConfig { StartHour = 9, EndHour = 17, WorkDays = new[] { 1, 2, 3, 4, 5 } },
        ["LK"] = new WorkHourConfig { StartHour = 8, EndHour = 17, WorkDays = new[] { 1, 2, 3, 4, 5 } }
    };

    public static WorkHourConfig GetWorkHours(string countryCode)
    {
        if (string.IsNullOrWhiteSpace(countryCode))
            return CountryConfigs["US"];

        return CountryConfigs.TryGetValue(countryCode.ToUpper(), out var config)
            ? config
            : CountryConfigs["US"];
    }

    public static IEnumerable<string> GetSupportedCountries() => CountryConfigs.Keys;
}

internal record WorkHourConfig
{
    public int StartHour { get; init; }
    public int EndHour { get; init; }
    public int[] WorkDays { get; init; } = Array.Empty<int>();
}

#endregion