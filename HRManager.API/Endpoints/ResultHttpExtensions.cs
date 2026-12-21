using HRManager.Application.Common;

namespace HRManager.API.Endpoints;

public static class ResultHttpExtensions
{
    public static IResult ToHttpResult<T>(this Result<T> result) =>
        result.IsSuccess ? Results.Ok(result.Value) : MapFailure(result);

    public static IResult ToHttpResult(this Result result) =>
        result.IsSuccess ? Results.NoContent() : MapFailure(result);

    private static IResult MapFailure(Result result)
    {
        var first = result.Errors.Count > 0 ? result.Errors[0] : null;
        return first?.Type switch
        {
            ResultErrorType.Validation => Results.ValidationProblem(
                result.Errors
                    .Where(error => error.Type == ResultErrorType.Validation)
                    .GroupBy(error => "request")
                    .ToDictionary(group => group.Key, group => group.Select(error => error.Message).ToArray())),
            ResultErrorType.Unauthorized => Results.Problem(
                title: "Unauthorized",
                detail: first.Message,
                statusCode: StatusCodes.Status401Unauthorized),
            ResultErrorType.Forbidden => Results.Problem(
                title: "Forbidden",
                detail: first.Message,
                statusCode: StatusCodes.Status403Forbidden),
            ResultErrorType.NotFound => Results.NotFound(new { errors = result.Errors }),
            ResultErrorType.Conflict => Results.Conflict(new { errors = result.Errors }),
            _ => Results.Problem(
                title: "Request failed",
                detail: string.Join("; ", result.Errors.Select(error => error.Message)),
                statusCode: StatusCodes.Status400BadRequest)
        };
    }
}
