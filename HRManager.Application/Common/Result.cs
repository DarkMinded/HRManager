namespace HRManager.Application.Common;

public enum ResultErrorType
{
    Validation,
    Unauthorized,
    Forbidden,
    NotFound,
    Conflict,
    Failure
}

public sealed record ResultError(ResultErrorType Type, string Message);

public class Result
{
    protected Result(bool isSuccess, IReadOnlyList<ResultError> errors)
    {
        IsSuccess = isSuccess;
        Errors = errors;
    }

    public bool IsSuccess { get; }
    public IReadOnlyList<ResultError> Errors { get; }
    public bool IsForbidden => Errors.Any(error => error.Type == ResultErrorType.Forbidden);

    public static Result Success() => new(true, []);

    public static Result Failure(params ResultError[] errors) => new(false, errors);

    public static Result Failure(IReadOnlyList<ResultError> errors) => new(false, errors);

    public static Result ValidationFailure(IEnumerable<string> messages) =>
        Failure(messages.Select(message => new ResultError(ResultErrorType.Validation, message)).ToList());

    public static Result Forbidden(string message) =>
        Failure(new ResultError(ResultErrorType.Forbidden, message));

    public static Result Unauthorized(string message) =>
        Failure(new ResultError(ResultErrorType.Unauthorized, message));

    public static Result NotFound(string message) =>
        Failure(new ResultError(ResultErrorType.NotFound, message));

    public static Result<T> Success<T>(T value) => new(true, value, []);

    public static Result<T> Failure<T>(params ResultError[] errors) => new(false, default, errors);

    public static Result<T> Failure<T>(IReadOnlyList<ResultError> errors) => new(false, default, errors);

    public static Result<T> NotFound<T>(string message) =>
        Failure<T>(new ResultError(ResultErrorType.NotFound, message));

    public static Result<T> ValidationFailure<T>(IEnumerable<string> messages) =>
        new(false, default, messages.Select(message => new ResultError(ResultErrorType.Validation, message)).ToList());

    public static TResponse CreateFailure<TResponse>(IReadOnlyList<ResultError> errors)
        where TResponse : Result
    {
        if (typeof(TResponse) == typeof(Result))
            return (TResponse)(object)new Result(false, errors);

        var resultType = typeof(Result<>).MakeGenericType(typeof(TResponse).GetGenericArguments()[0]);
        var constructor = resultType.GetConstructor(
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic,
            binder: null,
            types: [typeof(bool), typeof(TResponse).GetGenericArguments()[0], typeof(IReadOnlyList<ResultError>)],
            modifiers: null)!;

        return (TResponse)constructor.Invoke([false, null, errors]);
    }
}

public sealed class Result<T> : Result
{
    internal Result(bool isSuccess, T? value, IReadOnlyList<ResultError> errors)
        : base(isSuccess, errors)
    {
        Value = value;
    }

    public T? Value { get; }
}
