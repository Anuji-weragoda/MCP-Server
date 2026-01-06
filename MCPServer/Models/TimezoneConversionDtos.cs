using System.ComponentModel.DataAnnotations;

namespace MCPServer.Models;

public record ConvertTimezoneRequest(
    [Required(ErrorMessage = "Source timezone is required")]
    [MinLength(1, ErrorMessage = "Source timezone cannot be empty")]
    string SourceTimezone,
    
    [Required(ErrorMessage = "Target timezone is required")]
    [MinLength(1, ErrorMessage = "Target timezone cannot be empty")]
    string TargetTimezone,
    
    [Required(ErrorMessage = "DateTime is required")]
    DateTime DateTime
);

public record ConvertTimezoneResponse(
    DateTime ConvertedDateTime,
    string SourceOffset,
    string TargetOffset,
    bool IsDST
);
