using FluentAssertions;
using MCPServer.Validation;
using MCPServer.Exceptions;
using Xunit;

namespace MCPServer.Tests.Validation;

/// <summary>
/// Unit tests for TimezoneValidator
/// </summary>
public class TimezoneValidatorTests
{
    #region IsValidTimezoneId Tests

    [Theory]
    [InlineData("Pacific Standard Time", true)]
    [InlineData("Eastern Standard Time", true)]
    [InlineData("UTC", true)]
    [InlineData("GMT Standard Time", true)]
    [InlineData("India Standard Time", true)]
    [InlineData("Invalid Timezone", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void IsValidTimezoneId_VariousInputs_ShouldValidateCorrectly(string? timezoneId, bool expected)
    {
        // Act
        var result = TimezoneValidator.IsValidTimezoneId(timezoneId);

        // Assert
        result.Should().Be(expected);
    }

    #endregion

    #region ValidateTimezoneId Tests

    [Fact]
    public void ValidateTimezoneId_ValidTimezone_ShouldNotThrow()
    {
        // Arrange
        var timezoneId = "Pacific Standard Time";

        // Act
        Action act = () => TimezoneValidator.ValidateTimezoneId(timezoneId);

        // Assert
        act.Should().NotThrow();
    }

    [Fact]
    public void ValidateTimezoneId_InvalidTimezone_ShouldThrowValidationException()
    {
        // Arrange
        var timezoneId = "Invalid Timezone";

        // Act
        Action act = () => TimezoneValidator.ValidateTimezoneId(timezoneId);

        // Assert
        act.Should().Throw<ValidationException>()
            .WithMessage("*Invalid timezone ID*");
    }

    [Fact]
    public void ValidateTimezoneId_EmptyString_ShouldThrowValidationException()
    {
        // Arrange
        var timezoneId = "";

        // Act
        Action act = () => TimezoneValidator.ValidateTimezoneId(timezoneId);

        // Assert
        act.Should().Throw<ValidationException>();
    }

    [Fact]
    public void ValidateTimezoneId_Null_ShouldThrowValidationException()
    {
        // Arrange
        string? timezoneId = null;

        // Act
        Action act = () => TimezoneValidator.ValidateTimezoneId(timezoneId);

        // Assert
        act.Should().Throw<ValidationException>();
    }

    #endregion

    #region IsValidDateTime Tests

    [Theory]
    [InlineData("2025-12-31T10:00:00", true)]
    [InlineData("2025-12-31", true)]
    [InlineData("12/31/2025", true)]
    [InlineData("invalid-date", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void IsValidDateTime_VariousInputs_ShouldValidateCorrectly(string? dateTime, bool expected)
    {
        // Act
        var result = TimezoneValidator.IsValidDateTime(dateTime);

        // Assert
        result.Should().Be(expected);
    }

    #endregion

    #region IsValidDate Tests

    [Theory]
    [InlineData("2025-12-31", true)]
    [InlineData("2025-01-01", true)]
    [InlineData("invalid-date", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void IsValidDate_VariousInputs_ShouldValidateCorrectly(string? date, bool expected)
    {
        // Act
        var result = TimezoneValidator.IsValidDate(date);

        // Assert
        result.Should().Be(expected);
    }

    #endregion

    #region IsValidWorkHour Tests

    [Theory]
    [InlineData(0, true)]
    [InlineData(9, true)]
    [InlineData(17, true)]
    [InlineData(23, true)]
    [InlineData(-1, false)]
    [InlineData(24, false)]
    [InlineData(25, false)]
    public void IsValidWorkHour_VariousInputs_ShouldValidateCorrectly(int hour, bool expected)
    {
        // Act
        var result = TimezoneValidator.IsValidWorkHour(hour);

        // Assert
        result.Should().Be(expected);
    }

    #endregion

    #region ValidateWorkHours Tests

    [Fact]
    public void ValidateWorkHours_ValidRange_ShouldNotThrow()
    {
        // Act
        Action act = () => TimezoneValidator.ValidateWorkHours(9, 17);

        // Assert
        act.Should().NotThrow();
    }

    [Fact]
    public void ValidateWorkHours_StartGreaterThanEnd_ShouldThrowValidationException()
    {
        // Act
        Action act = () => TimezoneValidator.ValidateWorkHours(17, 9);

        // Assert
        act.Should().Throw<ValidationException>()
            .WithMessage("*Invalid work hours*");
    }

    [Fact]
    public void ValidateWorkHours_StartOutOfRange_ShouldThrowValidationException()
    {
        // Act
        Action act = () => TimezoneValidator.ValidateWorkHours(-1, 17);

        // Assert
        act.Should().Throw<ValidationException>();
    }

    [Fact]
    public void ValidateWorkHours_EndOutOfRange_ShouldThrowValidationException()
    {
        // Act
        Action act = () => TimezoneValidator.ValidateWorkHours(9, 25);

        // Assert
        act.Should().Throw<ValidationException>();
    }

    #endregion

    #region ValidateDateRange Tests

    [Fact]
    public void ValidateDateRange_ValidRange_ShouldNotThrow()
    {
        // Arrange
        var startDate = new DateOnly(2025, 1, 1);
        var endDate = new DateOnly(2025, 12, 31);

        // Act
        Action act = () => TimezoneValidator.ValidateDateRange(startDate, endDate);

        // Assert
        act.Should().NotThrow();
    }

    [Fact]
    public void ValidateDateRange_SameDate_ShouldNotThrow()
    {
        // Arrange
        var date = new DateOnly(2025, 1, 1);

        // Act
        Action act = () => TimezoneValidator.ValidateDateRange(date, date);

        // Assert
        act.Should().NotThrow();
    }

    [Fact]
    public void ValidateDateRange_StartAfterEnd_ShouldThrowValidationException()
    {
        // Arrange
        var startDate = new DateOnly(2025, 12, 31);
        var endDate = new DateOnly(2025, 1, 1);

        // Act
        Action act = () => TimezoneValidator.ValidateDateRange(startDate, endDate);

        // Assert
        act.Should().Throw<ValidationException>()
            .WithMessage("*Invalid date range*");
    }

    #endregion

    #region GetValidTimezoneIds Tests

    [Fact]
    public void GetValidTimezoneIds_ShouldReturnAllTimezones()
    {
        // Act
        var result = TimezoneValidator.GetValidTimezoneIds();

        // Assert
        result.Should().NotBeNull();
        result.Should().NotBeEmpty();
        result.Should().Contain("Pacific Standard Time");
        result.Should().Contain("Eastern Standard Time");
        result.Should().Contain("UTC");
    }

    #endregion
}
