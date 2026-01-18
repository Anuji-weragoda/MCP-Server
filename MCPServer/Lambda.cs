using Amazon.Lambda.Core;
using Amazon.Lambda.APIGatewayEvents;
using Amazon.Lambda.Serialization.SystemTextJson;
using System.Text;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

[assembly: LambdaSerializer(typeof(DefaultLambdaJsonSerializer))]

namespace MCPServer;

public class Lambda
{
    private static IServiceProvider? _services;
    private static readonly object _lock = new object();

    public async Task<APIGatewayHttpApiV2ProxyResponse> FunctionHandler(APIGatewayHttpApiV2ProxyRequest request, ILambdaContext context)
    {
        lock (_lock)
        {
            if (_services == null)
            {
                var services = new ServiceCollection();
                LambdaEntryPoint.ConfigureServices(services);
                _services = services.BuildServiceProvider();
            }
        }
        
        context.Logger.LogLine($"Handling request for {request.RequestContext.Http.Method} {request.RawPath}");
        
        try
        {
            // Create an application builder
            var appBuilder = new ApplicationBuilder(_services);
            LambdaEntryPoint.Configure(appBuilder);
            var pipeline = appBuilder.Build();
            
            // Create a service scope for this request
            using var scope = _services.CreateScope();
            
            // Create an HTTP context from the API Gateway event
            var httpContext = new DefaultHttpContext();
            httpContext.RequestServices = scope.ServiceProvider;
            httpContext.Request.Method = request.RequestContext.Http.Method;
            httpContext.Request.Path = request.RawPath;
            httpContext.Request.QueryString = new QueryString(request.RawQueryString ?? "");
            httpContext.Request.Scheme = "https";
            httpContext.Request.Host = new HostString(request.RequestContext.DomainName ?? "localhost");
            
            try
            {
                httpContext.Connection.RemoteIpAddress = System.Net.IPAddress.Parse(request.RequestContext.Http.SourceIp);
            }
            catch
            {
                httpContext.Connection.RemoteIpAddress = System.Net.IPAddress.Loopback;
            }
            
            // Add headers
            if (request.Headers != null)
            {
                foreach (var header in request.Headers)
                {
                    httpContext.Request.Headers[header.Key] = header.Value;
                }
            }
            
            // Add body if present
            if (!string.IsNullOrEmpty(request.Body))
            {
                var bodyBytes = request.IsBase64Encoded 
                    ? Convert.FromBase64String(request.Body)
                    : Encoding.UTF8.GetBytes(request.Body);
                httpContext.Request.Body = new MemoryStream(bodyBytes);
                httpContext.Request.ContentLength = bodyBytes.Length;
                
                // Set content type if not already set
                if (!httpContext.Request.Headers.ContainsKey("Content-Type") && 
                    request.Headers != null && request.Headers.ContainsKey("content-type"))
                {
                    httpContext.Request.ContentType = request.Headers["content-type"];
                }
                else if (!httpContext.Request.Headers.ContainsKey("Content-Type"))
                {
                    httpContext.Request.ContentType = "application/json";
                }
            }
            else
            {
                httpContext.Request.Body = new MemoryStream();
                httpContext.Request.ContentLength = 0;
            }
            
            // Prepare response stream
            var responseStream = new MemoryStream();
            httpContext.Response.Body = responseStream;
            
            // Invoke the pipeline
            await pipeline(httpContext);
            
            // Get response body
            responseStream.Seek(0, SeekOrigin.Begin);
            var responseBody = new StreamReader(responseStream).ReadToEnd();
            
            // Build response headers dictionary
            var responseHeaders = new Dictionary<string, string>();
            foreach (var header in httpContext.Response.Headers)
            {
                responseHeaders[header.Key] = header.Value.ToString();
            }
            
            context.Logger.LogLine($"Response Status: {httpContext.Response.StatusCode}");
            
            if (httpContext.Response.StatusCode == 404)
            {
                context.Logger.LogLine($"404 Debug - Path: '{httpContext.Request.Path}', Method: '{httpContext.Request.Method}'");
                context.Logger.LogLine($"404 Debug - ContentType: '{httpContext.Request.ContentType}', HasBody: {httpContext.Request.ContentLength > 0}");
            }
            
            if (httpContext.Response.StatusCode == 400)
            {
                context.Logger.LogLine($"400 Debug - Request Body: {request.Body}");
                context.Logger.LogLine($"400 Debug - Response Body: {responseBody}");
                context.Logger.LogLine($"400 Debug - ContentType: {httpContext.Request.ContentType}");
            }
            
            return new APIGatewayHttpApiV2ProxyResponse
            {
                StatusCode = httpContext.Response.StatusCode,
                Body = responseBody,
                Headers = responseHeaders,
                IsBase64Encoded = false
            };
        }
        catch (Exception ex)
        {
            context.Logger.LogLine($"Error: {ex.Message}\n{ex.StackTrace}");
            return new APIGatewayHttpApiV2ProxyResponse
            {
                StatusCode = 500,
                Body = $"{{\"error\": \"{ex.Message}\"}}",
                Headers = new Dictionary<string, string> { { "Content-Type", "application/json" } }
            };
        }
    }
}