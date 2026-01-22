using Amazon.Lambda.AspNetCoreServer;
using MCPServer.Models;
using MCPServer.Services;
using MCPServer.MCP;
using MCPServer.Middleware;
using MCPServer.Authentication;
using MCPServer.Filters;

namespace MCPServer;

/// <summary>
/// Lambda entry point - extends AspNetCoreServer to bridge API Gateway to ASP.NET Core
/// This uses the same Program.cs configuration as local development
/// </summary>
public class LambdaEntryPoint : APIGatewayHttpApiV2ProxyFunction
{
    /// <summary>
    /// Configure the web host builder - this is called once when Lambda cold starts
    /// </summary>
    protected override void Init(IWebHostBuilder builder)
    {
        // Use Program.cs configuration
        builder
            .UseStartup<LambdaStartup>()
            .UseLambdaServer();
    }
}

/// <summary>
/// Startup class for Lambda - reuses all configuration from Program.cs
/// </summary>
public class LambdaStartup
{
    public IConfiguration Configuration { get; }

    public LambdaStartup(IConfiguration configuration)
    {
        Configuration = configuration;
    }

    public void ConfigureServices(IServiceCollection services)
    {
        // Add all services (same as Program.cs)
        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new()
            {
                Title = "Time Zone Helper MCP Server API",
                Version = "v1",
                Description = "A Model Context Protocol (MCP) server for time zone operations and conversions"
            });
        });

        services.AddSingleton<HolidayConfiguration>();
        services.AddSingleton<ITimezoneService, TimezoneService>();
        services.AddSingleton<IAWSLambdaService, AWSLambdaService>();
        services.AddSingleton<MCPToolRegistry>();
        services.AddSingleton<MCPExecutor>();

        services.AddApiKeyAuthentication(Configuration);
        services.AddAuthorization();
        services.AddHealthChecks();

        services.AddCors(options =>
        {
            options.AddPolicy("AllowAll", policy =>
            {
                policy.AllowAnyOrigin()
                      .AllowAnyMethod()
                      .AllowAnyHeader();
            });
        });

        services.AddRouting();
    }

    public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
    {
        // Configure middleware (same as Program.cs)
        app.UseCustomExceptionHandler();

        if (env.IsDevelopment())
        {
            app.UseSwagger();
            app.UseSwaggerUI(options =>
            {
                options.SwaggerEndpoint("/swagger/v1/swagger.json", "Time Zone Helper API v1");
                options.RoutePrefix = string.Empty;
            });
        }

        app.UseCors("AllowAll");

        // Configure all endpoints
        app.UseRouting();
        app.UseAuthentication();
        app.UseAuthorization();
        app.UseEndpoints(endpoints =>
        {
            ConfigureEndpoints(endpoints);
        });
    }

    private void ConfigureEndpoints(IEndpointRouteBuilder endpoints)
    {
        // All endpoints from Program.cs
        endpoints.MapHealthChecks("/health");

        // Diagnostic endpoints
        endpoints.MapGet("/api/diagnostics/env", (IConfiguration config) =>
        {
            var holidaysEnv = Environment.GetEnvironmentVariable("HOLIDAYS");
            return Results.Ok(new { holidaysSet = !string.IsNullOrEmpty(holidaysEnv), length = holidaysEnv?.Length ?? 0 });
        }).AllowAnonymous();

        endpoints.MapGet("/api/diagnostics/holidays", (HolidayConfiguration holidayConfig) =>
        {
            var holidays = holidayConfig.GetHolidays();
            return Results.Ok(new { totalHolidays = holidays.Count, holidays });
        }).AllowAnonymous();

        endpoints.MapPost("/api/diagnostics/reload-holidays", (HolidayConfiguration holidayConfig) =>
        {
            holidayConfig.ClearCache();
            return Results.Ok(new { message = "Cache cleared" });
        }).AllowAnonymous();

        // MCP endpoints
        endpoints.MapPost("/mcp/tools", (MCPToolRegistry registry) =>
        {
            var tools = registry.GetToolDefinitions();
            return Results.Ok(new MCPToolsResponse { Tools = tools });
        }).RequireAuthorization();

        endpoints.MapPost("/mcp/execute", async (MCPExecuteRequest request, MCPExecutor executor, ILogger<LambdaStartup> logger) =>
        {
            if (string.IsNullOrWhiteSpace(request.Tool) || request.Parameters == null)
                return Results.BadRequest(new { error = "Invalid request" });

            var response = await executor.ExecuteTool(request.Tool, request.Parameters);
            
            // Log the actual response being returned
            var responseJson = System.Text.Json.JsonSerializer.Serialize(response);
            logger.LogInformation("MCP Execute Response for tool '{Tool}': {Response}", request.Tool, responseJson);
            
            return response.Success ? Results.Ok(response) : Results.BadRequest(response);
        }).RequireAuthorization();

        // Timezone endpoints
        endpoints.MapGet("/api/timezones", (ITimezoneService svc) =>
        {
            var tzs = TimeZoneInfo.GetSystemTimeZones().Select(tz => new { tz.Id, tz.DisplayName }).ToList();
            return Results.Ok(tzs);
        }).RequireAuthorization();

        endpoints.MapPost("/api/timezones/info", async (TimezoneInfoRequest req, ITimezoneService svc) =>
            await ValidationFilter.ValidateAndExecute(req, async () => Results.Ok(await svc.GetTimezoneInfo(req))))
        .RequireAuthorization();

        endpoints.MapPost("/api/timezones/convert", async (ConvertTimezoneRequest req, ITimezoneService svc) =>
            await ValidationFilter.ValidateAndExecute(req, async () => Results.Ok(await svc.ConvertTimezone(req))))
        .RequireAuthorization();

        endpoints.MapPost("/api/timezones/meeting-finder", async (MeetingFinderRequest req, ITimezoneService svc) =>
            await ValidationFilter.ValidateAndExecute(req, async () => Results.Ok(await svc.FindMeetingWindows(req))))
        .RequireAuthorization();

        endpoints.MapPost("/api/timezones/countdown", async (CountdownRequest req, ITimezoneService svc) =>
            await ValidationFilter.ValidateAndExecute(req, async () => Results.Ok(await svc.CalculateCountdown(req))))
        .RequireAuthorization();

        endpoints.MapPost("/api/timezones/business-days", async (BusinessDaysRequest req, ITimezoneService svc) =>
            await ValidationFilter.ValidateAndExecute(req, async () => Results.Ok(await svc.CalculateBusinessDays(req))))
        .RequireAuthorization();
    }
}
