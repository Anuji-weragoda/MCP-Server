using MCPServer.Models;
using MCPServer.Services;
using MCPServer.MCP;
using MCPServer.Middleware;
using MCPServer.Authentication;
using MCPServer.Filters;

// Entry point for local development (dotnet run)
var builder = WebApplication.CreateBuilder(args);

// ========== Configure Services ==========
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

// Core Services
builder.Services.AddSingleton<HolidayConfiguration>();
builder.Services.AddSingleton<ITimezoneService, TimezoneService>();
builder.Services.AddSingleton<IAWSLambdaService, AWSLambdaService>();

// MCP Services
builder.Services.AddSingleton<MCPToolRegistry>();
builder.Services.AddSingleton<MCPExecutor>();

// Authentication & Authorization
builder.Services.AddApiKeyAuthentication(builder.Configuration);
builder.Services.AddAuthorization();

// Health Checks
builder.Services.AddHealthChecks();

// CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

builder.Services.AddRouting();

var app = builder.Build();

// ========== Configure Middleware ==========
app.UseCustomExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "Time Zone Helper API v1");
        options.RoutePrefix = string.Empty;
    });
}

app.UseCors("AllowAll");
app.UseAuthentication();
app.UseAuthorization();
app.UseHttpsRedirection();

// ========== Configure Endpoints ==========
app.MapHealthChecks("/health").AllowAnonymous();

// Diagnostic Endpoints
app.MapGet("/api/diagnostics/env", (IConfiguration config) =>
{
    var holidaysEnv = Environment.GetEnvironmentVariable("HOLIDAYS");
    var configValue = config["HOLIDAYS"];
    return Results.Ok(new
    {
        fromEnvironment = new
        {
            isSet = !string.IsNullOrEmpty(holidaysEnv),
            length = holidaysEnv?.Length ?? 0,
            preview = holidaysEnv?.Substring(0, Math.Min(200, holidaysEnv?.Length ?? 0)) ?? "NULL"
        },
        fromConfiguration = new
        {
            isSet = !string.IsNullOrEmpty(configValue),
            length = configValue?.Length ?? 0,
            preview = configValue?.Substring(0, Math.Min(200, configValue?.Length ?? 0)) ?? "NULL"
        }
    });
}).AllowAnonymous().WithName("CheckEnvironmentVariable").WithOpenApi();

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
}).AllowAnonymous().WithName("GetLoadedHolidays").WithOpenApi();

app.MapPost("/api/diagnostics/reload-holidays", (HolidayConfiguration holidayConfig) =>
{
    holidayConfig.ClearCache();
    var holidays = holidayConfig.GetHolidays();
    var countryCounts = holidays
        .GroupBy(h => h.CountryCode)
        .Select(g => new { Country = g.Key, Count = g.Count() })
        .ToList();
    return Results.Ok(new
    {
        message = "Cache cleared and holidays reloaded",
        totalHolidays = holidays.Count,
        countries = countryCounts,
        sampleHolidays = holidays.OrderBy(h => h.Date).Take(5).ToList()
    });
}).AllowAnonymous().WithName("ReloadHolidays").WithOpenApi();

// MCP Protocol Endpoints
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
}).RequireAuthorization().WithName("GetMCPTools").WithOpenApi();

app.MapPost("/mcp/execute", async (MCPExecuteRequest request, MCPExecutor executor) =>
{
    try
    {
        if (string.IsNullOrWhiteSpace(request.Tool))
            return Results.BadRequest(new { error = "Tool name is required" });
        if (request.Parameters == null)
            return Results.BadRequest(new { error = "Parameters are required" });

        var response = await executor.ExecuteTool(request.Tool, request.Parameters);
        return response.Success ? Results.Ok(response) : Results.BadRequest(response);
    }
    catch (Exception ex)
    {
        return Results.Problem(detail: ex.Message, statusCode: 500);
    }
}).RequireAuthorization().WithName("ExecuteMCPTool").WithOpenApi();

// Timezone API Endpoints
app.MapGet("/api/timezones", (ITimezoneService timezoneService) =>
{
    var timeZones = TimeZoneInfo.GetSystemTimeZones()
        .Select(tz => new TimeZoneDto(tz.Id, tz.DisplayName, tz.StandardName, tz.BaseUtcOffset.ToString()))
        .ToList();
    return Results.Ok(timeZones);
}).RequireAuthorization().WithName("GetAllTimeZones").WithOpenApi();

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
}).RequireAuthorization().WithName("GetTimezoneInfo").WithOpenApi();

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
}).RequireAuthorization().WithName("ConvertTimezone").WithOpenApi();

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
}).RequireAuthorization().WithName("FindMeetingWindows").WithOpenApi();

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
}).RequireAuthorization().WithName("CalculateCountdown").WithOpenApi();

app.MapPost("/api/timezones/business-days", async (BusinessDaysRequest request, ITimezoneService timezoneService) =>
{
    return await ValidationFilter.ValidateAndExecute(request, async () =>
    {
        try
        {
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
}).RequireAuthorization().WithName("CalculateBusinessDays").WithOpenApi();

await app.RunAsync();

// DTOs
record TimeZoneDto(string Id, string DisplayName, string StandardName, string BaseUtcOffset);

// Make Program class public for integration tests
public partial class Program { }