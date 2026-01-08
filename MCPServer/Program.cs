using MCPServer.Models;
using MCPServer.Services;
using MCPServer.MCP;
using MCPServer.Middleware;
using MCPServer.Authentication;
using MCPServer.Filters;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new() 
    { 
        Title = "Time Zone Helper MCP Server API", 
        Version = "v1",
        Description = "A Model Context Protocol (MCP) server for time zone operations and conversions"
    });
});
builder.Services.AddSingleton<HolidayConfiguration>();
// Register timezone service
builder.Services.AddSingleton<ITimezoneService, TimezoneService>();

// Register MCP services
builder.Services.AddSingleton<MCPToolRegistry>();
builder.Services.AddSingleton<MCPExecutor>();

// Add API Key authentication
builder.Services.AddApiKeyAuthentication(builder.Configuration);

// Add health checks
builder.Services.AddHealthChecks();

// Add CORS configuration
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
    
    options.AddPolicy("ProductionPolicy", policy =>
    {
        policy.WithOrigins(builder.Configuration.GetSection("AllowedOrigins").Get<string[]>() ?? Array.Empty<string>())
              .AllowAnyMethod()
              .AllowAnyHeader()
              .AllowCredentials();
    });
});

var app = builder.Build();

// Configure global exception handler (must be first)
app.UseCustomExceptionHandler();

// Configure the HTTP request pipeline
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "Time Zone Helper API v1");
        options.RoutePrefix = string.Empty; // Serve Swagger UI at root
    });
}

// Enable CORS for all environments
app.UseCors("AllowAll");

// Enable authentication and authorization
app.UseAuthentication();
app.UseAuthorization();

app.UseHttpsRedirection();

// Health check endpoint
app.MapHealthChecks("/health").WithName("HealthCheck");

// ============================
// MCP Protocol Endpoints
// ============================

app.MapPost("/mcp/tools", (MCPToolRegistry registry) =>
{
    try
    {
        var tools = registry.GetToolDefinitions();
        var response = new MCPToolsResponse { Tools = tools };
        return Results.Ok(response);
    }
    catch (Exception ex)
    {
        return Results.Problem(detail: ex.Message, statusCode: 500);
    }
})
.RequireAuthorization()
.WithName("GetMCPTools")
.WithDescription("Get all available MCP tool definitions following Model Context Protocol specification")
.WithOpenApi();

app.MapPost("/mcp/execute", async (MCPExecuteRequest request, MCPExecutor executor) =>
{
    try
    {
        // Validate request
        if (string.IsNullOrWhiteSpace(request.Tool))
            return Results.BadRequest(new { error = "Tool name is required" });

        if (request.Parameters == null)
            return Results.BadRequest(new { error = "Parameters are required" });

        var response = await executor.ExecuteTool(request.Tool, request.Parameters);
        
        if (response.Success)
            return Results.Ok(response);
        else
            return Results.BadRequest(response);
    }
    catch (Exception ex)
    {
        return Results.Problem(detail: ex.Message, statusCode: 500);
    }
})
.RequireAuthorization()
.WithName("ExecuteMCPTool")
.WithDescription("Execute an MCP tool call with the specified parameters")
.WithOpenApi();

// Time Zone API Endpoints
app.MapGet("/api/timezones", (ITimezoneService timezoneService) =>
{
    var timeZones = TimeZoneInfo.GetSystemTimeZones()
        .Select(tz => new TimeZoneDto(
            tz.Id,
            tz.DisplayName,
            tz.StandardName,
            tz.BaseUtcOffset.ToString()
        ))
        .ToList();
    
    return Results.Ok(timeZones);
})
.RequireAuthorization()
.WithName("GetAllTimeZones")
.WithDescription("Get all available time zones")
.WithOpenApi();

app.MapPost("/api/timezones/info", async (TimezoneInfoRequest request, ITimezoneService timezoneService) =>
{
    return await ValidationFilter.ValidateAndExecute(request, async () =>
    {
        try
        {
            var response = await timezoneService.GetTimezoneInfo(request);
            return Results.Ok(response);
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { error = ex.Message });
        }
    });
})
.RequireAuthorization()
.WithName("GetTimezoneInfo")
.WithDescription("Get detailed information about a specific timezone")
.WithOpenApi();

app.MapPost("/api/timezones/convert", async (ConvertTimezoneRequest request, ITimezoneService timezoneService) =>
{
    return await ValidationFilter.ValidateAndExecute(request, async () =>
    {
        try
        {
            var response = await timezoneService.ConvertTimezone(request);
            return Results.Ok(response);
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { error = ex.Message });
        }
    });
})
.RequireAuthorization()
.WithName("ConvertTimezone")
.WithDescription("Convert time from one timezone to another with DST handling")
.WithOpenApi();

app.MapPost("/api/timezones/meeting-finder", async (MeetingFinderRequest request, ITimezoneService timezoneService) =>
{
    return await ValidationFilter.ValidateAndExecute(request, async () =>
    {
        try
        {
            var response = await timezoneService.FindMeetingWindows(request);
            return Results.Ok(response);
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { error = ex.Message });
        }
    });
})
.RequireAuthorization()
.WithName("FindMeetingWindows")
.WithDescription("Find optimal meeting times across multiple timezones")
.WithOpenApi();

app.MapPost("/api/timezones/countdown", async (CountdownRequest request, ITimezoneService timezoneService) =>
{
    return await ValidationFilter.ValidateAndExecute(request, async () =>
    {
        try
        {
            var response = await timezoneService.CalculateCountdown(request);
            return Results.Ok(response);
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { error = ex.Message });
        }
    });
})
.RequireAuthorization()
.WithName("CalculateCountdown")
.WithDescription("Calculate countdown to a target datetime")
.WithOpenApi();

app.MapPost("/api/timezone/business-days", async (BusinessDaysRequest request, ITimezoneService timezoneService) =>
{
    return await ValidationFilter.ValidateAndExecute(request, async () =>
    {
        try
        {
            // Additional business logic validation
            if (request.StartDate > request.EndDate)
                return Results.BadRequest(new { error = "StartDate must be before or equal to EndDate" });

            var response = await timezoneService.CalculateBusinessDays(request);
            return Results.Ok(response);
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            return Results.Problem(detail: ex.Message, statusCode: 500);
        }
    });
})
.RequireAuthorization()
.WithName("CalculateBusinessDays")
.WithDescription("Calculate business days between two dates, excluding weekends and holidays")
.WithOpenApi();

// Diagnostic endpoint to check loaded holidays
app.MapGet("/api/diagnostics/holidays", (HolidayConfiguration holidayConfig) =>
{
    var holidays = holidayConfig.GetHolidays();
    var countryCounts = holidays
        .GroupBy(h => h.CountryCode)
        .Select(g => new { Country = g.Key, Count = g.Count() })
        .ToList();

    return Results.Ok(new
    {
        totalHolidays = holidays.Count,
        countries = countryCounts,
        holidays = holidays.OrderBy(h => h.Date).ToList()
    });
})
.RequireAuthorization()
.WithName("GetLoadedHolidays")
.WithDescription("Diagnostic endpoint - view all currently loaded holidays by country")
.WithOpenApi();

app.Run();

// Simple DTOs for basic endpoints
record TimeZoneDto(string Id, string DisplayName, string StandardName, string BaseUtcOffset);

// Make Program class public for integration tests
public partial class Program { }
