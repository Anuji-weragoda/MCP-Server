using MCPServer;
using MCPServer.Models;
using MCPServer.Services;
using MCPServer.MCP;
using MCPServer.Middleware;
using MCPServer.Authentication;
using MCPServer.Filters;

var app = LambdaEntryPoint.BuildApplication();
await app.RunAsync();

// Simple DTOs for basic endpoints
record TimeZoneDto(string Id, string DisplayName, string StandardName, string BaseUtcOffset);

// Make Program class public for integration tests
public partial class Program { }