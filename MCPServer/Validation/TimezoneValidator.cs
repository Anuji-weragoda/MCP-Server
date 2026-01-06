using MCPServer.Exceptions;

namespace MCPServer.Validation;

public static class TimezoneValidator
{
    private static readonly HashSet<string> ValidTimezoneIds;

    static TimezoneValidator()
    {
        // Cache all valid timezone IDs for performance
        ValidTimezoneIds = TimeZoneInfo.GetSystemTimeZones()
            .Select(tz => tz.Id)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
    }

        public static bool IsValidTimezoneId(string? timezoneId)
    {
        if (string.IsNullOrWhiteSpace(timezoneId))
            return false;

        return ValidTimezoneIds.Contains(timezoneId);
    }

        /// <exception cref="ValidationException">Thrown when timezone ID is invalid</exception>
    public static void ValidateTimezoneId(string? timezoneId, string parameterName = "timezoneId")
    {
        if (string.IsNullOrWhiteSpace(timezoneId))
        {
            throw new ValidationException($"{parameterName} cannot be null or empty");
        }

        if (!IsValidTimezoneId(timezoneId))
        {
            throw new ValidationException(
                $"Invalid timezone ID: '{timezoneId}'",
                new Dictionary<string, string[]>
                {
                    [parameterName] = new[] { $"The timezone '{timezoneId}' does not exist. Use a valid timezone identifier like 'Pacific Standard Time' or 'UTC'." }
                }
            );
        }
    }

        public static bool IsValidDateTime(string? dateTimeString)
    {
        if (string.IsNullOrWhiteSpace(dateTimeString))
            return false;

        return DateTime.TryParse(dateTimeString, out _);
    }

        /// <exception cref="ValidationException">Thrown when datetime is invalid</exception>
    public static void ValidateDateTime(string? dateTimeString, string parameterName = "dateTime")
    {
        if (string.IsNullOrWhiteSpace(dateTimeString))
        {
            throw new ValidationException($"{parameterName} cannot be null or empty");
        }

        if (!IsValidDateTime(dateTimeString))
        {
            throw new ValidationException(
                $"Invalid datetime format: '{dateTimeString}'",
                new Dictionary<string, string[]>
                {
                    [parameterName] = new[] { "DateTime must be in ISO 8601 format (e.g., '2025-12-31T10:00:00')" }
                }
            );
        }
    }

        public static bool IsValidDate(string? dateString)
    {
        if (string.IsNullOrWhiteSpace(dateString))
            return false;

        return DateOnly.TryParse(dateString, out _);
    }

        /// <exception cref="ValidationException">Thrown when date is invalid</exception>
    public static void ValidateDate(string? dateString, string parameterName = "date")
    {
        if (string.IsNullOrWhiteSpace(dateString))
        {
            throw new ValidationException($"{parameterName} cannot be null or empty");
        }

        if (!IsValidDate(dateString))
        {
            throw new ValidationException(
                $"Invalid date format: '{dateString}'",
                new Dictionary<string, string[]>
                {
                    [parameterName] = new[] { "Date must be in ISO 8601 format (e.g., '2025-12-31')" }
                }
            );
        }
    }

        public static bool IsValidWorkHour(int hour)
    {
        return hour >= 0 && hour <= 23;
    }

        /// <exception cref="ValidationException">Thrown when hours are invalid</exception>
    public static void ValidateWorkHours(int startHour, int endHour)
    {
        var errors = new Dictionary<string, string[]>();

        if (!IsValidWorkHour(startHour))
        {
            errors["workStartHour"] = new[] { "Work start hour must be between 0 and 23" };
        }

        if (!IsValidWorkHour(endHour))
        {
            errors["workEndHour"] = new[] { "Work end hour must be between 0 and 23" };
        }

        if (IsValidWorkHour(startHour) && IsValidWorkHour(endHour) && startHour >= endHour)
        {
            errors["workHours"] = new[] { "Work start hour must be less than work end hour" };
        }

        if (errors.Count > 0)
        {
            throw new ValidationException("Invalid work hours", errors);
        }
    }

        /// <exception cref="ValidationException">Thrown when date range is invalid</exception>
    public static void ValidateDateRange(DateOnly startDate, DateOnly endDate)
    {
        if (startDate > endDate)
        {
            throw new ValidationException(
                "Invalid date range",
                new Dictionary<string, string[]>
                {
                    ["dateRange"] = new[] { "Start date must be before or equal to end date" }
                }
            );
        }
    }

        public static IReadOnlyCollection<string> GetValidTimezoneIds()
    {
        return ValidTimezoneIds;
    }
}
