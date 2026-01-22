using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;

namespace MCPServer.Filters;

public static class ValidationFilter
{
    public static (bool IsValid, List<string> Errors) ValidateModel<T>(T model) where T : class
    {
        var errors = new List<string>();
        var validationContext = new ValidationContext(model);
        var validationResults = new List<ValidationResult>();

        bool isValid = Validator.TryValidateObject(model, validationContext, validationResults, validateAllProperties: true);

        if (!isValid)
        {
            errors.AddRange(validationResults
                .Where(vr => vr.ErrorMessage != null)
                .Select(vr => vr.ErrorMessage!));
        }

        return (isValid, errors);
    }

    public static async Task<IResult> ValidateAndExecute<T>(T model, Func<Task<IResult>> onValid) where T : class
    {
        var (isValid, errors) = ValidateModel(model);

        if (!isValid)
        {
            return Results.BadRequest(new
            {
                error = "Validation failed",
                statusCode = 400,
                validationErrors = errors,
                timestamp = DateTime.UtcNow
            });
        }

        return await onValid();
    }

    public static IResult ValidateAndExecute<T>(T model, Func<IResult> onValid) where T : class
    {
        var (isValid, errors) = ValidateModel(model);

        if (!isValid)
        {
            return Results.BadRequest(new
            {
                error = "Validation failed",
                statusCode = 400,
                validationErrors = errors,
                timestamp = DateTime.UtcNow
            });
        }

        return onValid();
    }
}
