using MediatR;

namespace HRManager.Application.Common.Behaviors;

public sealed class ValidationBehavior<TRequest, TResponse>
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
    where TResponse : Result
{
    private readonly TimeProvider _timeProvider;

    public ValidationBehavior(TimeProvider timeProvider)
    {
        _timeProvider = timeProvider;
    }

    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        if (request is not IValidatable validatable)
            return await next(cancellationToken);

        var errors = validatable.Validate(_timeProvider.GetUtcNow().UtcDateTime);
        if (errors.Count == 0)
            return await next(cancellationToken);

        return Result.CreateFailure<TResponse>(errors);
    }
}
