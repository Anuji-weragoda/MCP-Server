namespace MCPServer.Services;

public static class CountryWorkHours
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

public record WorkHourConfig
{
    public int StartHour { get; init; }
    public int EndHour { get; init; }
    public int[] WorkDays { get; init; } = Array.Empty<int>();
}
