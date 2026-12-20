using Inventory.SharedKernel;

namespace Inventory.Api.Http;

public static class CustomResults
{
    public static IResult Problem(Error error)
    {
        var statusCode = error.Type switch
        {
            ErrorType.Validation => StatusCodes.Status400BadRequest,
            ErrorType.NotFound => StatusCodes.Status404NotFound,
            ErrorType.Conflict => StatusCodes.Status409Conflict,
            ErrorType.PreconditionFailed => StatusCodes.Status412PreconditionFailed,
            ErrorType.BusinessRule => StatusCodes.Status422UnprocessableEntity,
            ErrorType.PreconditionRequired => StatusCodes.Status428PreconditionRequired,
            _ => StatusCodes.Status500InternalServerError,
        };

        var extensions = new Dictionary<string, object?> { ["code"] = error.Code };
        if (error.Details is not null)
        {
            foreach (var (key, value) in error.Details)
                extensions[key] = value;
        }

        if (error.FieldErrors is not null)
        {
            return Results.ValidationProblem(
                error.FieldErrors.ToDictionary(entry => entry.Key, entry => entry.Value),
                detail: error.Description,
                statusCode: statusCode,
                extensions: extensions);
        }

        return Results.Problem(
            detail: error.Description,
            statusCode: statusCode,
            title: GetStatusTitle(statusCode),
            extensions: extensions);
    }

    private static string GetStatusTitle(int statusCode) => statusCode switch
    {
        400 => "Bad request",
        401 => "Unauthorized",
        404 => "Not found",
        409 => "Conflict",
        412 => "Precondition failed",
        422 => "Unprocessable entity",
        428 => "Precondition required",
        _ => "Error",
    };
}
