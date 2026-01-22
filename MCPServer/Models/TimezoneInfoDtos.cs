using System.ComponentModel.DataAnnotations;

namespace MCPServer.Models;

public record TimezoneInfoRequest(
    [Required(ErrorMessage = "Timezone ID is required")]
    [MinLength(1, ErrorMessage = "Timezone ID cannot be empty")]
    string TimezoneId
);

public record TimezoneInfoResponse(
    string TimezoneId,
    string DisplayName,
    DateTime CurrentTime,
    string UtcOffset,
    bool IsDaylightSavingTime,
    string StandardName,
    string DaylightName
);
