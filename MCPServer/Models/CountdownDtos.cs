using System.ComponentModel.DataAnnotations;

namespace MCPServer.Models;

public record CountdownRequest(
    [Required(ErrorMessage = "Target datetime is required")]
    DateTime TargetDateTime,
    
    [Required(ErrorMessage = "Source timezone is required")]
    [MinLength(1, ErrorMessage = "Source timezone cannot be empty")]
    string SourceTimezone
);

public record CountdownResponse(
    int Days,
    int Hours,
    int Minutes,
    int Seconds,
    long TotalSeconds,
    bool IsPast
);
