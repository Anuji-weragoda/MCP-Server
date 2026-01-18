using Amazon.Lambda.Core;
using Amazon.Lambda.RuntimeSupport;
using MCPServer.Models;
using MCPServer.Services;
using MCPServer.MCP;
using MCPServer.Middleware;
using MCPServer.Authentication;
using MCPServer.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Logging;
using System.Diagnostics;
using Microsoft.Extensions.ObjectPool;
using Microsoft.AspNetCore.Http;

namespace MCPServer
{
    public class LambdaEntryPoint
    {
        public static void ConfigureServices(IServiceCollection services)
        {
            // Add logging first - required by many services
            services.AddLogging(builder =>
            {
                builder.AddConsole();
                builder.SetMinimumLevel(Microsoft.Extensions.Logging.LogLevel.Information);
            });

            // Add configuration
            var configuration = new ConfigurationBuilder()
                .AddEnvironmentVariables()
                .Build();
            services.AddSingleton<IConfiguration>(configuration);

            // Add required infrastructure services
            services.AddSingleton<DiagnosticListener>(new DiagnosticListener("Microsoft.AspNetCore"));
            services.AddSingleton<DiagnosticSource>(services => services.GetRequiredService<DiagnosticListener>());
            services.AddSingleton<ObjectPoolProvider, DefaultObjectPoolProvider>();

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
            services.AddSingleton<MCPToolRegistry>();
            services.AddSingleton<MCPExecutor>();
            
            // Add API Key authentication
            services.AddApiKeyAuthentication(configuration);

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
            services.AddAuthorization();
        }

        public static void Configure(IApplicationBuilder app)
        {
            app.UseRouting();
            app.UseCors("AllowAll");
            app.UseAuthentication();
            app.UseAuthorization();

            app.UseEndpoints(endpoints =>
            {
                ConfigureEndpoints(endpoints);
            });
        }

        private static void ConfigureEndpoints(IEndpointRouteBuilder endpoints)
        {
            // Health check
            endpoints.MapHealthChecks("/health");

            // Diagnostic endpoints
            endpoints.MapGet("/api/diagnostics/env", () =>
            {
                var holidaysEnv = Environment.GetEnvironmentVariable("HOLIDAYS");
                return Results.Ok(new
                {
                    fromEnvironment = new
                    {
                        isSet = !string.IsNullOrEmpty(holidaysEnv),
                        length = holidaysEnv?.Length ?? 0
                    }
                });
            }).AllowAnonymous();

            endpoints.MapGet("/api/diagnostics/holidays", (HolidayConfiguration holidayConfig) =>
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
            }).AllowAnonymous();

            endpoints.MapPost("/api/diagnostics/reload-holidays", (HolidayConfiguration holidayConfig) =>
            {
                holidayConfig.ClearCache();
                var holidays = holidayConfig.GetHolidays();
                return Results.Ok(new
                {
                    message = "Cache cleared and holidays reloaded",
                    totalHolidays = holidays.Count
                });
            }).AllowAnonymous();

            // MCP endpoints
            endpoints.MapPost("/mcp/tools", (MCPToolRegistry registry) =>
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
            }).RequireAuthorization();

            endpoints.MapPost("/mcp/execute", async (HttpContext context, MCPExecutor executor) =>
            {
                try
                {
                    var request = await context.Request.ReadFromJsonAsync<MCPExecuteRequest>();
                    if (request == null)
                        return Results.BadRequest(new { error = "Request body is required" });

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
            }).RequireAuthorization();

            // Timezone endpoints
            endpoints.MapGet("/api/timezones", (ITimezoneService timezoneService) =>
            {
                var timeZones = TimeZoneInfo.GetSystemTimeZones()
                    .Select(tz => new TimeZoneDto(tz.Id, tz.DisplayName, tz.StandardName, tz.BaseUtcOffset.ToString()))
                    .ToList();
                return Results.Ok(timeZones);
            }).RequireAuthorization();

            endpoints.MapPost("/api/timezones/info", async (HttpContext context, ITimezoneService timezoneService) =>
            {
                try
                {
                    // Try to read and deserialize the request
                    TimezoneInfoRequest? request = null;
                    try
                    {
                        request = await context.Request.ReadFromJsonAsync<TimezoneInfoRequest>();
                    }
                    catch (Exception ex)
                    {
                        return Results.BadRequest(new { error = "Invalid JSON format", details = ex.Message });
                    }

                    if (request == null)
                    {
                        return Results.BadRequest(new { error = "Request body is required" });
                    }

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
                }
                catch (Exception ex)
                {
                    return Results.BadRequest(new { error = "Unexpected error", details = ex.Message, stack = ex.StackTrace });
                }
            }).RequireAuthorization();

            endpoints.MapPost("/api/timezones/convert", async (HttpContext context, ITimezoneService timezoneService) =>
            {
                try
                {
                    var request = await context.Request.ReadFromJsonAsync<ConvertTimezoneRequest>();
                    if (request == null)
                        return Results.BadRequest(new { error = "Request body is required" });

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
                }
                catch (Exception ex)
                {
                    return Results.BadRequest(new { error = "Invalid request", details = ex.Message });
                }
            }).RequireAuthorization();

            endpoints.MapPost("/api/timezones/meeting-finder", async (HttpContext context, ITimezoneService timezoneService) =>
            {
                try
                {
                    var request = await context.Request.ReadFromJsonAsync<MeetingFinderRequest>();
                    if (request == null)
                        return Results.BadRequest(new { error = "Request body is required" });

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
                }
                catch (Exception ex)
                {
                    return Results.BadRequest(new { error = "Invalid request", details = ex.Message });
                }
            }).RequireAuthorization();

            endpoints.MapPost("/api/timezones/countdown", async (HttpContext context, ITimezoneService timezoneService) =>
            {
                try
                {
                    var request = await context.Request.ReadFromJsonAsync<CountdownRequest>();
                    if (request == null)
                        return Results.BadRequest(new { error = "Request body is required" });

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
                }
                catch (Exception ex)
                {
                    return Results.BadRequest(new { error = "Invalid request", details = ex.Message });
                }
            }).RequireAuthorization();

            endpoints.MapPost("/api/timezones/business-days", async (HttpContext context, ITimezoneService timezoneService) =>
            {
                try
                {
                    var request = await context.Request.ReadFromJsonAsync<BusinessDaysRequest>();
                    if (request == null)
                        return Results.BadRequest(new { error = "Request body is required" });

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
                }
                catch (Exception ex)
                {
                    return Results.BadRequest(new { error = "Invalid request", details = ex.Message });
                }
            }).RequireAuthorization();
        }

        public static WebApplication BuildApplication()
        {
            var builder = WebApplication.CreateBuilder();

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
            // Diagnostic Endpoints (for troubleshooting)
            // ============================

            // Check environment variable reading
            app.MapGet("/api/diagnostics/env", () =>
            {
                var holidaysEnv = Environment.GetEnvironmentVariable("HOLIDAYS");
                var configValue = builder.Configuration["HOLIDAYS"];

                return Results.Ok(new
                {
                    fromEnvironment = new
                    {
                        isSet = !string.IsNullOrEmpty(holidaysEnv),
                        length = holidaysEnv?.Length ?? 0,
                        first200 = holidaysEnv?.Substring(0, Math.Min(200, holidaysEnv?.Length ?? 0)) ?? "NULL"
                    },
                    fromConfiguration = new
                    {
                        isSet = !string.IsNullOrEmpty(configValue),
                        length = configValue?.Length ?? 0,
                        first200 = configValue?.Substring(0, Math.Min(200, configValue?.Length ?? 0)) ?? "NULL"
                    }
                });
            })
            .AllowAnonymous()
            .WithName("CheckEnvironmentVariable")
            .WithDescription("Diagnostic - Check if HOLIDAYS environment variable is readable")
            .WithOpenApi();

            // View all loaded holidays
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
            .AllowAnonymous()
            .WithName("GetLoadedHolidays")
            .WithDescription("Diagnostic - View all currently loaded holidays by country")
            .WithOpenApi();

            // Force reload holidays (clear cache)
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
            })
            .AllowAnonymous()
            .WithName("ReloadHolidays")
            .WithDescription("Diagnostic - Force reload holidays from environment variable")
            .WithOpenApi();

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

            // ============================
            // Time Zone API Endpoints
            // ============================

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

            return app;
        }

        record TimeZoneDto(string Id, string DisplayName, string StandardName, string BaseUtcOffset);
    }
}