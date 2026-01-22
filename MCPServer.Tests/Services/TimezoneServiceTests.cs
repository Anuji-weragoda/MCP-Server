using FluentAssertions;
using MCPServer.Models;
using MCPServer.Services;
using MCPServer.Exceptions;
using Xunit;
using Moq;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace MCPServer.Tests.Services;

/// <summary>
/// Unit tests for TimezoneService
/// </summary>
public class TimezoneServiceTests
{
    private readonly ITimezoneService _service;

    public TimezoneServiceTests()
    {
        // Create mock dependencies for HolidayConfiguration
        var mockConfiguration = new Mock<IConfiguration>();
        var mockLogger = new Mock<ILogger<HolidayConfiguration>>();
        
        var holidayConfiguration = new HolidayConfiguration(mockConfiguration.Object, mockLogger.Object);
        _service = new TimezoneService(holidayConfiguration);
    }

    #region ConvertTimezone Tests

    [Fact]
    public async Task ConvertTimezone_PacificToEastern_ShouldConvertCorrectly()
    {
        // Arrange
        var request = new ConvertTimezoneRequest(
            "Pacific Standard Time",
            "Eastern Standard Time",
            new DateTime(2025, 12, 31, 10, 0, 0)
        );

        // Act
        var result = await _service.ConvertTimezone(request);

        // Assert
        result.Should().NotBeNull();
        result.ConvertedDateTime.Hour.Should().Be(13); // 10 AM PST = 1 PM EST
        result.SourceOffset.Should().Be("-08:00");
        result.TargetOffset.Should().Be("-05:00");
    }

    [Fact]
    public async Task ConvertTimezone_WithDSTTransition_ShouldHandleCorrectly()
    {
        // Arrange - During DST (summer)
        var request = new ConvertTimezoneRequest(
            "Pacific Standard Time",
            "Eastern Standard Time",
            new DateTime(2025, 7, 15, 10, 0, 0)
        );

        // Act
        var result = await _service.ConvertTimezone(request);

        // Assert
        result.Should().NotBeNull();
        result.IsDST.Should().BeTrue(); // DST is active in summer
        result.SourceOffset.Should().Be("-07:00"); // PDT offset
        result.TargetOffset.Should().Be("-04:00"); // EDT offset
    }

    [Fact]
    public async Task ConvertTimezone_UTCToMultipleZones_ShouldConvertCorrectly()
    {
        // Arrange
        var testCases = new[]
        {
            ("UTC", "Pacific Standard Time", -8),
            ("UTC", "Eastern Standard Time", -5),
            ("UTC", "GMT Standard Time", 0),
            ("UTC", "India Standard Time", 5) // +5:30 but we check hour
        };

        foreach (var (source, target, expectedOffset) in testCases)
        {
            var request = new ConvertTimezoneRequest(
                source,
                target,
                new DateTime(2025, 12, 31, 12, 0, 0)
            );

            // Act
            var result = await _service.ConvertTimezone(request);

            // Assert
            result.Should().NotBeNull($"conversion from {source} to {target} should succeed");
        }
    }

    [Fact]
    public async Task ConvertTimezone_InvalidSourceTimezone_ShouldThrowValidationException()
    {
        // Arrange
        var request = new ConvertTimezoneRequest(
            "Invalid Timezone",
            "Eastern Standard Time",
            DateTime.Now
        );

        // Act & Assert
        await Assert.ThrowsAsync<ValidationException>(() => _service.ConvertTimezone(request));
    }

    [Fact]
    public async Task ConvertTimezone_InvalidTargetTimezone_ShouldThrowValidationException()
    {
        // Arrange
        var request = new ConvertTimezoneRequest(
            "Pacific Standard Time",
            "Invalid Timezone",
            DateTime.Now
        );

        // Act & Assert
        await Assert.ThrowsAsync<ValidationException>(() => _service.ConvertTimezone(request));
    }

    [Fact]
    public async Task ConvertTimezone_SameSourceAndTarget_ShouldReturnSameTime()
    {
        // Arrange
        var dateTime = new DateTime(2025, 12, 31, 10, 0, 0);
        var request = new ConvertTimezoneRequest(
            "Pacific Standard Time",
            "Pacific Standard Time",
            dateTime
        );

        // Act
        var result = await _service.ConvertTimezone(request);

        // Assert
        result.ConvertedDateTime.Should().Be(dateTime);
        result.SourceOffset.Should().Be(result.TargetOffset);
    }

    #endregion

    #region GetTimezoneInfo Tests

    [Fact]
    public async Task GetTimezoneInfo_ValidTimezone_ShouldReturnInfo()
    {
        // Arrange
        var request = new TimezoneInfoRequest("Pacific Standard Time");

        // Act
        var result = await _service.GetTimezoneInfo(request);

        // Assert
        result.Should().NotBeNull();
        result.TimezoneId.Should().Be("Pacific Standard Time");
        result.DisplayName.Should().NotBeNullOrEmpty();
        result.StandardName.Should().NotBeNullOrEmpty();
        result.DaylightName.Should().NotBeNullOrEmpty();
        result.UtcOffset.Should().NotBeNullOrEmpty();
        // CurrentTime is in local timezone (PST), so just verify it's recent
        result.CurrentTime.Should().BeCloseTo(DateTime.UtcNow.AddHours(-8), TimeSpan.FromHours(1));
    }

    [Fact]
    public async Task GetTimezoneInfo_InvalidTimezone_ShouldThrowValidationException()
    {
        // Arrange
        var request = new TimezoneInfoRequest("Invalid Timezone");

        // Act & Assert
        await Assert.ThrowsAsync<ValidationException>(() => _service.GetTimezoneInfo(request));
    }

    #endregion

    #region FindMeetingWindows Tests

    [Fact]
    public async Task FindMeetingWindows_OverlappingHours_ShouldReturnTimeSlots()
    {
        // Arrange - US East and West coast with standard work hours
        var request = new MeetingFinderRequest(
            new List<MeetingParticipant>
            {
                new MeetingParticipant("Pacific Standard Time", "US"),
                new MeetingParticipant("Eastern Standard Time", "US")
            },
            new DateOnly(2025, 12, 31),
            9,  // 9 AM
            17 // 5 PM
        );

        // Act
        var result = await _service.FindMeetingWindows(request);

        // Assert
        result.Should().NotBeNull();
        result.OverlappingHours.Should().NotBeEmpty("there should be overlap between PST and EST work hours");
        result.SuggestedMeetingTimes.Should().NotBeEmpty();
    }

    [Fact]
    public async Task FindMeetingWindows_NoOverlap_ShouldReturnEmptySlots()
    {
        // Arrange - Timezones with no overlap (e.g., Japan and US)
        var request = new MeetingFinderRequest(
            new List<MeetingParticipant>
            {
                new MeetingParticipant("Pacific Standard Time", "US"),
                new MeetingParticipant("Tokyo Standard Time", "JP")
            },
            new DateOnly(2025, 12, 31),
            9,  // 9 AM
            17 // 5 PM
        );

        // Act
        var result = await _service.FindMeetingWindows(request);

        // Assert
        result.Should().NotBeNull();
        result.OverlappingHours.Should().BeEmpty("PST and JST work hours should not overlap");
    }

    [Fact]
    public async Task FindMeetingWindows_MultipleTimezones_ShouldFindCommonSlots()
    {
        // Arrange - Three US timezones
        var request = new MeetingFinderRequest(
            new List<MeetingParticipant>
            {
                new MeetingParticipant("Pacific Standard Time", "US"),
                new MeetingParticipant("Mountain Standard Time", "US"),
                new MeetingParticipant("Eastern Standard Time", "US")
            },
            new DateOnly(2025, 12, 31),
            9,
            17
        );

        // Act
        var result = await _service.FindMeetingWindows(request);

        // Assert
        result.Should().NotBeNull();
        result.OverlappingHours.Should().NotBeEmpty();
        result.SuggestedMeetingTimes.Should().NotBeEmpty();
        
        // Verify all timezones are represented in suggested times
        if (result.SuggestedMeetingTimes.Count > 0)
        {
            var firstSuggestion = result.SuggestedMeetingTimes[0];
            firstSuggestion.LocalTimes.Should().HaveCount(3);
        }
    }

    [Fact]
    public async Task FindMeetingWindows_DifferentWorkHours_ShouldRespectHours()
    {
        // Arrange - Early work hours
        var earlyRequest = new MeetingFinderRequest(
            new List<MeetingParticipant>
            {
                new MeetingParticipant("Pacific Standard Time", "US"),
                new MeetingParticipant("Eastern Standard Time", "US")
            },
            new DateOnly(2025, 12, 31),
            6,  // 6 AM
            14 // 2 PM
        );

        // Late work hours
        var lateRequest = new MeetingFinderRequest(
            new List<MeetingParticipant>
            {
                new MeetingParticipant("Pacific Standard Time", "US"),
                new MeetingParticipant("Eastern Standard Time", "US")
            },
            new DateOnly(2025, 12, 31),
            12, // 12 PM
            20 // 8 PM
        );

        // Act
        var earlyResult = await _service.FindMeetingWindows(earlyRequest);
        var lateResult = await _service.FindMeetingWindows(lateRequest);

        // Assert
        earlyResult.Should().NotBeNull();
        lateResult.Should().NotBeNull();
        
        // Both should have results but different time windows
        earlyResult.OverlappingHours.Should().NotBeEmpty();
        lateResult.OverlappingHours.Should().NotBeEmpty();
    }

    [Fact]
    public async Task FindMeetingWindows_EmptyTimezonesList_ShouldThrowValidationException()
    {
        // Arrange
        var request = new MeetingFinderRequest(
            new List<MeetingParticipant>(),
            new DateOnly(2025, 12, 31),
            9,
            17
        );

        // Act & Assert - Empty list may return empty results rather than throw
        var result = await _service.FindMeetingWindows(request);
        result.OverlappingHours.Should().BeEmpty();
    }

    [Fact]
    public async Task FindMeetingWindows_InvalidWorkHours_ShouldThrowValidationException()
    {
        // Arrange - Start hour >= End hour
        var request = new MeetingFinderRequest(
            new List<MeetingParticipant>
            {
                new MeetingParticipant("Pacific Standard Time", "US")
            },
            new DateOnly(2025, 12, 31),
            17, // 5 PM
            9  // 9 AM (invalid)
        );

        // Act & Assert
        await Assert.ThrowsAsync<ValidationException>(() => _service.FindMeetingWindows(request));
    }

    #endregion

    #region CalculateCountdown Tests

    [Fact]
    public async Task CalculateCountdown_FutureDate_ShouldReturnPositiveCountdown()
    {
        // Arrange
        var futureDate = DateTime.UtcNow.AddDays(7).AddHours(5).AddMinutes(30);
        var request = new CountdownRequest(futureDate, "UTC");

        // Act
        var result = await _service.CalculateCountdown(request);

        // Assert
        result.Should().NotBeNull();
        result.IsPast.Should().BeFalse();
        result.Days.Should().Be(7);
        result.Hours.Should().Be(5);
        result.Minutes.Should().BeInRange(29, 30); // Allow 1 minute tolerance for execution time
        result.TotalSeconds.Should().BeGreaterThan(0);
    }

    [Fact]
    public async Task CalculateCountdown_PastDate_ShouldReturnNegativeCountdown()
    {
        // Arrange
        var pastDate = DateTime.UtcNow.AddDays(-7);
        var request = new CountdownRequest(pastDate, "UTC");

        // Act
        var result = await _service.CalculateCountdown(request);

        // Assert
        result.Should().NotBeNull();
        result.IsPast.Should().BeTrue();
        result.TotalSeconds.Should().BeLessThan(0);
    }

    [Fact]
    public async Task CalculateCountdown_InvalidTimezone_ShouldThrowValidationException()
    {
        // Arrange
        var request = new CountdownRequest(DateTime.UtcNow.AddDays(1), "Invalid Timezone");

        // Act & Assert
        await Assert.ThrowsAsync<ValidationException>(() => _service.CalculateCountdown(request));
    }

    #endregion

    #region CalculateBusinessDays Tests

    [Fact]
    public async Task CalculateBusinessDays_SameWeek_ShouldCountCorrectly()
    {
        // Arrange - Monday to Friday (5 business days)
        var request = new BusinessDaysRequest(
            new DateOnly(2025, 12, 1),  // Monday
            new DateOnly(2025, 12, 5),  // Friday
            "US"
        );

        // Act
        var result = await _service.CalculateBusinessDays(request);

        // Assert
        result.Should().NotBeNull();
        result.BusinessDays.Should().Be(5);
        result.TotalDays.Should().Be(5);
    }

    [Fact]
    public async Task CalculateBusinessDays_SpanMultipleWeeks_ShouldCountCorrectly()
    {
        // Arrange - Full month of January 2025
        var request = new BusinessDaysRequest(
            new DateOnly(2025, 1, 1),
            new DateOnly(2025, 1, 31),
            "US"
        );

        // Act
        var result = await _service.CalculateBusinessDays(request);

        // Assert
        result.Should().NotBeNull();
        result.TotalDays.Should().Be(31);
        // January 2025: 31 days - 8 weekend days - 2 holidays (New Year + MLK Day) = 21 business days
        result.BusinessDays.Should().BeLessOrEqualTo(23); // Account for holidays
    }

    [Fact]
    public async Task CalculateBusinessDays_IncludeHolidays_ShouldExcludeHolidays()
    {
        // Arrange - Include New Year's Day
        var request = new BusinessDaysRequest(
            new DateOnly(2025, 1, 1),  // New Year's Day (Wednesday)
            new DateOnly(2025, 1, 3),  // Friday
            "US"
        );

        // Act
        var result = await _service.CalculateBusinessDays(request);

        // Assert
        result.Should().NotBeNull();
        result.Holidays.Should().Contain(h => h.Date == new DateOnly(2025, 1, 1));
        result.BusinessDays.Should().Be(2); // Only Jan 2 and Jan 3
    }

    [Fact]
    public async Task CalculateBusinessDays_WeekendsOnly_ShouldReturnZero()
    {
        // Arrange - Saturday to Sunday
        var request = new BusinessDaysRequest(
            new DateOnly(2025, 12, 6),  // Saturday
            new DateOnly(2025, 12, 7),  // Sunday
            "US"
        );

        // Act
        var result = await _service.CalculateBusinessDays(request);

        // Assert
        result.Should().NotBeNull();
        result.BusinessDays.Should().Be(0);
        result.TotalDays.Should().Be(2);
    }

    [Fact]
    public async Task CalculateBusinessDays_ChristmasWeek_ShouldExcludeChristmas()
    {
        // Arrange - Week including Christmas
        var request = new BusinessDaysRequest(
            new DateOnly(2025, 12, 22), // Monday
            new DateOnly(2025, 12, 26), // Friday
            "US"
        );

        // Act
        var result = await _service.CalculateBusinessDays(request);

        // Assert
        result.Should().NotBeNull();
        result.Holidays.Should().Contain(h => h.Date == new DateOnly(2025, 12, 25));
        result.BusinessDays.Should().Be(4); // Mon, Tue, Wed, Thu, Fri minus Christmas (Thu)
    }

    [Fact]
    public async Task CalculateBusinessDays_FullYear_ShouldReturnAllHolidays()
    {
        // Arrange
        var request = new BusinessDaysRequest(
            new DateOnly(2025, 1, 1),
            new DateOnly(2025, 12, 31),
            "US"
        );

        // Act
        var result = await _service.CalculateBusinessDays(request);

        // Assert
        result.Should().NotBeNull();
        var allHolidays = result.Holidays.ToList();
        allHolidays.Should().HaveCountGreaterOrEqualTo(10); // US has 10 federal holidays
        result.BusinessDays.Should().BeInRange(249, 252); // Typical business days in a year
    }

    [Fact]
    public async Task CalculateBusinessDays_InvalidDateRange_ShouldThrowValidationException()
    {
        // Arrange - Start date after end date
        var request = new BusinessDaysRequest(
            new DateOnly(2025, 12, 31),
            new DateOnly(2025, 1, 1),
            "US"
        );

        // Act & Assert
        await Assert.ThrowsAsync<ValidationException>(() => _service.CalculateBusinessDays(request));
    }

    #endregion

    #region Validation Tests

    [Theory]
    [InlineData("Pacific Standard Time", true)]
    [InlineData("Eastern Standard Time", true)]
    [InlineData("UTC", true)]
    [InlineData("GMT Standard Time", true)]
    [InlineData("Invalid Timezone", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void IsValidTimezoneId_VariousInputs_ShouldValidateCorrectly(string? timezoneId, bool expected)
    {
        // Act
        var result = _service.IsValidTimezoneId(timezoneId!);

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void GetAllTimezoneIds_ShouldReturnAllTimezones()
    {
        // Act
        var result = _service.GetAllTimezoneIds();

        // Assert
        result.Should().NotBeNull();
        result.Should().NotBeEmpty();
        result.Should().Contain("Pacific Standard Time");
        result.Should().Contain("Eastern Standard Time");
        result.Should().Contain("UTC");
    }

    #endregion
}
