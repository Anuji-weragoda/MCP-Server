using System.Net;
using System.Text.Json;
using MCPServer.Exceptions;

namespace MCPServer.Middleware;

public class ExceptionHandlerMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlerMiddleware> _logger;

    public ExceptionHandlerMiddleware(RequestDelegate next, ILogger<ExceptionHandlerMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        _logger.LogError(exception, "An unhandled exception occurred");

        var response = CreateErrorResponse(exception, context.Request.Path);

        context.Response.ContentType = "application/json";
        context.Response.StatusCode = response.StatusCode;

        var options = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = true
        };

        var json = JsonSerializer.Serialize(response, options);
        await context.Response.WriteAsync(json);
    }

    private ErrorResponse CreateErrorResponse(Exception exception, string path)
    {
        return exception switch
        {
            ValidationException validationEx => new ErrorResponse
            {
                Error = validationEx.Message,
                StatusCode = (int)HttpStatusCode.BadRequest,
                Details = validationEx.ValidationErrors,
                Path = path
            },
            NotFoundException notFoundEx => new ErrorResponse
            {
                Error = notFoundEx.Message,
                StatusCode = (int)HttpStatusCode.NotFound,
                Details = new
                {
                    resourceType = notFoundEx.ResourceType,
                    resourceId = notFoundEx.ResourceId
                },
                Path = path
            },
            ArgumentException argEx => new ErrorResponse
            {
                Error = argEx.Message,
                StatusCode = (int)HttpStatusCode.BadRequest,
                Details = new { parameterName = argEx.ParamName },
                Path = path
            },
            TimeZoneNotFoundException tzEx => new ErrorResponse
            {
                Error = "Invalid timezone identifier",
                StatusCode = (int)HttpStatusCode.BadRequest,
                Details = new { message = tzEx.Message },
                Path = path
            },
            _ => new ErrorResponse
            {
                Error = "An internal server error occurred",
                StatusCode = (int)HttpStatusCode.InternalServerError,
                Details = new { message = exception.Message },
                Path = path
            }
        };
    }
}

public static class ExceptionHandlerMiddlewareExtensions
{
    public static IApplicationBuilder UseCustomExceptionHandler(this IApplicationBuilder builder)
    {
        return builder.UseMiddleware<ExceptionHandlerMiddleware>();
    }
}
