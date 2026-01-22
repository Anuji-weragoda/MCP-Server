namespace MCPServer.Exceptions;

public class ValidationException : Exception
{
    public Dictionary<string, string[]>? ValidationErrors { get; }

    public ValidationException(string message) : base(message)
    {
    }

    public ValidationException(string message, Dictionary<string, string[]> validationErrors) 
        : base(message)
    {
        ValidationErrors = validationErrors;
    }

    public ValidationException(string message, Exception innerException) 
        : base(message, innerException)
    {
    }
}

public class NotFoundException : Exception
{
    public string? ResourceType { get; }
    public string? ResourceId { get; }

    public NotFoundException(string message) : base(message)
    {
    }

    public NotFoundException(string resourceType, string resourceId) 
        : base($"{resourceType} with ID '{resourceId}' was not found")
    {
        ResourceType = resourceType;
        ResourceId = resourceId;
    }

    public NotFoundException(string message, Exception innerException) 
        : base(message, innerException)
    {
    }
}
