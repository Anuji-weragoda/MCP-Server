namespace MCPServer.Authentication;

public static class ApiKeyAuthenticationExtensions
{
    public static IServiceCollection AddApiKeyAuthentication(
        this IServiceCollection services, 
        IConfiguration configuration)
    {
        // Get API keys from configuration
        var apiKeys = configuration.GetSection("ApiKeys:Keys").Get<string[]>() ?? Array.Empty<string>();
        
        if (apiKeys.Length == 0)
        {
            throw new InvalidOperationException(
                "No API keys configured. Please add at least one API key in appsettings.json under ApiKeys:Keys");
        }

        services.AddAuthentication(options =>
        {
            options.DefaultAuthenticateScheme = ApiKeyAuthenticationOptions.DefaultScheme;
            options.DefaultChallengeScheme = ApiKeyAuthenticationOptions.DefaultScheme;
        })
        .AddScheme<ApiKeyAuthenticationOptions, ApiKeyAuthenticationHandler>(
            ApiKeyAuthenticationOptions.DefaultScheme, 
            options =>
            {
                options.ApiKeys = new HashSet<string>(apiKeys);
            });

        services.AddAuthorization();

        return services;
    }
}
