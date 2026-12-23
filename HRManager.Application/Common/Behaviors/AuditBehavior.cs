using HRManager.Domain.Entities;
using MediatR;

namespace HRManager.Application.Common.Behaviors;

public sealed class AuditBehavior<TRequest, TResponse>
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
    where TResponse : Result
{
    private readonly ICurrentUser _currentUser;
    private readonly IAuditWriter _auditWriter;
    private readonly TimeProvider _timeProvider;

    public AuditBehavior(
        ICurrentUser currentUser,
        IAuditWriter auditWriter,
        TimeProvider timeProvider)
    {
        _currentUser = currentUser;
        _auditWriter = auditWriter;
        _timeProvider = timeProvider;
    }

    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        if (request is not IAuditedRequest audited)
            return await next(cancellationToken);

        var currentUser = await _currentUser.GetCurrentUserAsync(cancellationToken);
        TResponse result;
        try
        {
            result = await next(cancellationToken);
        }
        catch (Exception exception)
        {
            await WriteAuditAsync(
                audited,
                currentUser,
                AuditOutcomeCatalog.Failure,
                $"{exception.GetType().Name}: {exception.Message}",
                cancellationToken);
            throw;
        }

        var details = result.IsSuccess
            ? null
            : string.Join("; ", result.Errors.Select(error => error.Message));

        await WriteAuditAsync(
            audited,
            currentUser,
            result.IsSuccess ? AuditOutcomeCatalog.Success : AuditOutcomeCatalog.Failure,
            details,
            cancellationToken);

        return result;
    }

    private Task WriteAuditAsync(
        IAuditedRequest audited,
        CurrentUserInfo currentUser,
        string outcome,
        string? details,
        CancellationToken cancellationToken)
    {
        return _auditWriter.WriteAsync(
            new AuditLogEntry(
                Action: audited.AuditAction,
                EntityType: audited.EntityType,
                EntityId: null,
                Outcome: outcome,
                Details: details,
                UserId: currentUser.UserId,
                UserName: currentUser.UserName,
                OccurredAtUtc: _timeProvider.GetUtcNow().UtcDateTime),
            cancellationToken);
    }
}
