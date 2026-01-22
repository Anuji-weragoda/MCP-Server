using System.ComponentModel.DataAnnotations;

namespace MCPServer.Models;

public record MeetingFinderRequest(
    [Required(ErrorMessage = "Participants list is required")]
    [MinLength(1, ErrorMessage = "At least one participant is required")]
    List<MeetingParticipant> Participants,
    
    [Required(ErrorMessage = "Date is required")]
    DateOnly Date,
    
    int? CustomStartHour = null,
    
    int? CustomEndHour = null
);

public record MeetingParticipant(
    [Required(ErrorMessage = "Timezone ID is required")]
    [MinLength(1, ErrorMessage = "Timezone ID cannot be empty")]
    string TimezoneId,
    
    [Required(ErrorMessage = "Country code is required")]
    [StringLength(2, MinimumLength = 2, ErrorMessage = "Country code must be 2 characters")]
    string CountryCode
);

public record MeetingFinderResponse(
    List<TimeSlot> OverlappingHours,
    List<SuggestedMeetingTime> SuggestedMeetingTimes,
    List<string>? HolidayWarnings = null
);

public record TimeSlot(
    DateTime StartTime,
    DateTime EndTime
);

public record SuggestedMeetingTime(
    DateTime UtcTime,
    Dictionary<string, MeetingTimeDetail> LocalTimes,
    int DurationMinutes
);

public record MeetingTimeDetail(
    DateTime LocalTime,
    string TimezoneId,
    string DisplayName
);
