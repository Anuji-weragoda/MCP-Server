using System.Text.Json.Serialization;

namespace MCPServer.MCP;

public record MCPToolDefinition
{
    [JsonPropertyName("name")]
    public required string Name { get; init; }
    
    [JsonPropertyName("description")]
    public required string Description { get; init; }
    
    [JsonPropertyName("inputSchema")]
    public required MCPInputSchema InputSchema { get; init; }
}

public record MCPInputSchema
{
    [JsonPropertyName("type")]
    public string Type { get; init; } = "object";
    
    [JsonPropertyName("properties")]
    public required Dictionary<string, MCPProperty> Properties { get; init; }
    
    [JsonPropertyName("required")]
    public List<string> Required { get; init; } = new();
}

public record MCPProperty
{
    [JsonPropertyName("type")]
    public required string Type { get; init; }
    
    [JsonPropertyName("description")]
    public string? Description { get; init; }
    
    [JsonPropertyName("enum")]
    public List<string>? Enum { get; init; }
    
    [JsonPropertyName("format")]
    public string? Format { get; init; }
    
    [JsonPropertyName("minimum")]
    public int? Minimum { get; init; }
    
    [JsonPropertyName("maximum")]
    public int? Maximum { get; init; }
    
    [JsonPropertyName("items")]
    public MCPProperty? Items { get; init; }
}

public record MCPExecuteRequest
{
    [JsonPropertyName("tool")]
    public required string Tool { get; init; }
    
    [JsonPropertyName("parameters")]
    public required Dictionary<string, object> Parameters { get; init; }
}

public record MCPExecuteResponse
{
    [JsonPropertyName("success")]
    public bool Success { get; init; }
    
    [JsonPropertyName("result")]
    public object? Result { get; init; }
    
    [JsonPropertyName("error")]
    public string? Error { get; init; }
}

public record MCPToolsResponse
{
    [JsonPropertyName("tools")]
    public required List<MCPToolDefinition> Tools { get; init; }
}
