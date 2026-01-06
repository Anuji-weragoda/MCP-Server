using MCPServer.Models;
using MCPServer.Exceptions;
using MCPServer.Validation;

namespace MCPServer.Services;

public class TimezoneService : ITimezoneService
{
    private static readonly HashSet<string> ValidTimezoneIds;

    static TimezoneService()
    {
        // Cache all valid timezone IDs for performance
        ValidTimezoneIds = TimeZoneInfo.GetSystemTimeZones()
            .Select(tz => tz.Id)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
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

        var response = new MeetingFinderResponse(overlappingSlots, suggestedTimes);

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

        var holidays = GetHolidays(request.StartDate, request.EndDate, request.CountryCode);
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

    private static List<Holiday> GetHolidays(DateOnly startDate, DateOnly endDate, string countryCode)
    {
        if (countryCode.Equals("US", StringComparison.OrdinalIgnoreCase))
        {
            return GetUSFederalHolidays(startDate, endDate);
        }

        // Default: return empty list for other countries
        return new List<Holiday>();
    }

    private static List<Holiday> GetUSFederalHolidays(DateOnly startDate, DateOnly endDate)
    {
        var holidays = new List<Holiday>();
        var startYear = startDate.Year;
        var endYear = endDate.Year;

        for (int year = startYear; year <= endYear; year++)
        {
            // New Year's Day - January 1
            AddHolidayIfInRange(holidays, new DateOnly(year, 1, 1), "New Year's Day", "US", startDate, endDate);

            // Martin Luther King Jr. Day - Third Monday in January
            AddHolidayIfInRange(holidays, GetNthDayOfWeek(year, 1, DayOfWeek.Monday, 3), "Martin Luther King Jr. Day", "US", startDate, endDate);

            // Presidents' Day - Third Monday in February
            AddHolidayIfInRange(holidays, GetNthDayOfWeek(year, 2, DayOfWeek.Monday, 3), "Presidents' Day", "US", startDate, endDate);

            // Memorial Day - Last Monday in May
            AddHolidayIfInRange(holidays, GetLastDayOfWeek(year, 5, DayOfWeek.Monday), "Memorial Day", "US", startDate, endDate);

            // Independence Day - July 4
            AddHolidayIfInRange(holidays, new DateOnly(year, 7, 4), "Independence Day", "US", startDate, endDate);

            // Labor Day - First Monday in September
            AddHolidayIfInRange(holidays, GetNthDayOfWeek(year, 9, DayOfWeek.Monday, 1), "Labor Day", "US", startDate, endDate);

            // Columbus Day - Second Monday in October
            AddHolidayIfInRange(holidays, GetNthDayOfWeek(year, 10, DayOfWeek.Monday, 2), "Columbus Day", "US", startDate, endDate);

            // Veterans Day - November 11
            AddHolidayIfInRange(holidays, new DateOnly(year, 11, 11), "Veterans Day", "US", startDate, endDate);

            // Thanksgiving - Fourth Thursday in November
            AddHolidayIfInRange(holidays, GetNthDayOfWeek(year, 11, DayOfWeek.Thursday, 4), "Thanksgiving", "US", startDate, endDate);

            // Christmas - December 25
            AddHolidayIfInRange(holidays, new DateOnly(year, 12, 25), "Christmas", "US", startDate, endDate);
        }

        return holidays.OrderBy(h => h.Date).ToList();
    }

    private static void AddHolidayIfInRange(List<Holiday> holidays, DateOnly date, string name, string countryCode, DateOnly startDate, DateOnly endDate)
    {
        if (date >= startDate && date <= endDate)
        {
            holidays.Add(new Holiday(date, name, countryCode));
        }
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

    #endregion
}
