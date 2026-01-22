namespace MCPServer.Exceptions;

public record ErrorResponse
{
    public required string Error { get; init; }
    public required int StatusCode { get; init; }
    public object? Details { get; init; }
    public DateTime Timestamp { get; init; } = DateTime.UtcNow;
    public string? Path { get; init; }
}
