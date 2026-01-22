using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;
using System.Security.Claims;
using System.Text.Encodings.Web;

namespace MCPServer.Authentication;

public class ApiKeyAuthenticationHandler : AuthenticationHandler<ApiKeyAuthenticationOptions>
{
    private const string ApiKeyHeaderName = "X-API-Key";

    public ApiKeyAuthenticationHandler(
        IOptionsMonitor<ApiKeyAuthenticationOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder) : base(options, logger, encoder)
    {
    }

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue(ApiKeyHeaderName, out var apiKeyHeaderValues))
        {
            return Task.FromResult(AuthenticateResult.Fail("API Key header not found. Please provide X-API-Key header."));
        }

        var providedApiKey = apiKeyHeaderValues.FirstOrDefault();

        if (string.IsNullOrWhiteSpace(providedApiKey))
        {
            return Task.FromResult(AuthenticateResult.Fail("API Key is empty"));
        }

        if (!Options.ApiKeys.Contains(providedApiKey))
        {
            Logger.LogWarning("Invalid API Key attempt: {ApiKey}", providedApiKey.Substring(0, Math.Min(4, providedApiKey.Length)) + "***");
            return Task.FromResult(AuthenticateResult.Fail("Invalid API Key"));
        }

        var claims = new[] 
        { 
            new Claim(ClaimTypes.Name, "API Client"),
            new Claim("ApiKey", providedApiKey)
        };
        
        var identity = new ClaimsIdentity(claims, Scheme.Name);
        var principal = new ClaimsPrincipal(identity);
        var ticket = new AuthenticationTicket(principal, Scheme.Name);

        Logger.LogInformation("API Key authentication successful");
        return Task.FromResult(AuthenticateResult.Success(ticket));
    }

    protected override Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        Response.StatusCode = 401;
        Response.ContentType = "application/json";
        
        var errorResponse = new
        {
            error = "Unauthorized",
            message = "Valid API Key is required. Please provide X-API-Key header.",
            statusCode = 401,
            timestamp = DateTime.UtcNow
        };
        
        return Response.WriteAsJsonAsync(errorResponse);
    }

    protected override Task HandleForbiddenAsync(AuthenticationProperties properties)
    {
        Response.StatusCode = 403;
        Response.ContentType = "application/json";
        
        var errorResponse = new
        {
            error = "Forbidden",
            message = "Access denied. Your API Key does not have sufficient permissions.",
            statusCode = 403,
            timestamp = DateTime.UtcNow
        };
        
        return Response.WriteAsJsonAsync(errorResponse);
    }
}

public class ApiKeyAuthenticationOptions : AuthenticationSchemeOptions
{
    public const string DefaultScheme = "ApiKey";
    public HashSet<string> ApiKeys { get; set; } = new();
}
