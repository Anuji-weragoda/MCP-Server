using System.ComponentModel.DataAnnotations;

namespace MCPServer.Models;

public record BusinessDaysRequest(
    [Required(ErrorMessage = "Start date is required")]
    DateOnly StartDate,
    
    [Required(ErrorMessage = "End date is required")]
    DateOnly EndDate,
    
    [StringLength(2, MinimumLength = 2, ErrorMessage = "Country code must be 2 characters")]
    string CountryCode = "US"
);

public record BusinessDaysResponse(
    int BusinessDays,
    int TotalDays,
    List<Holiday> Holidays
);

public record Holiday(
    DateOnly Date,
    string Name,
    string CountryCode
);
