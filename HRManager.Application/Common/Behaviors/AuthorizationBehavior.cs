using HRManager.Domain.Entities;
using MediatR;

namespace HRManager.Application.Common.Behaviors;

public sealed class AuthorizationBehavior<TRequest, TResponse>
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
    where TResponse : Result
{
    private readonly ICurrentUser _currentUser;
    private readonly IPermissionService _permissionService;
    private readonly IAuditWriter _auditWriter;
    private readonly TimeProvider _timeProvider;

    public AuthorizationBehavior(
        ICurrentUser currentUser,
        IPermissionService permissionService,
        IAuditWriter auditWriter,
        TimeProvider timeProvider)
    {
        _currentUser = currentUser;
        _permissionService = permissionService;
        _auditWriter = auditWriter;
        _timeProvider = timeProvider;
    }

    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        if (request is not IRequirePermission required)
            return await next(cancellationToken);

        var currentUser = await _currentUser.GetCurrentUserAsync(cancellationToken);
        if (!currentUser.IsAuthenticated || currentUser.UserId is not Guid userId)
        {
            await WriteDeniedAuditAsync(
                required.PermissionKey,
                null,
                currentUser.UserName,
                "Authentication required.",
                cancellationToken);
            return Result.CreateFailure<TResponse>(
                [new ResultError(ResultErrorType.Unauthorized, "Authentication required.")]);
        }

        if (!await _permissionService.HasPermissionAsync(userId, required.PermissionKey, cancellationToken))
        {
            await WriteDeniedAuditAsync(
                required.PermissionKey,
                userId,
                currentUser.UserName,
                $"Permission '{required.PermissionKey}' is required.",
                cancellationToken);
            return Result.CreateFailure<TResponse>(
                [new ResultError(ResultErrorType.Forbidden, $"Permission '{required.PermissionKey}' is required.")]);
        }

        return await next(cancellationToken);
    }

    private Task WriteDeniedAuditAsync(
        string permissionKey,
        Guid? userId,
        string? userName,
        string details,
        CancellationToken cancellationToken)
    {
        return _auditWriter.WriteAsync(
            new AuditLogEntry(
                Action: "authorization.denied",
                EntityType: "Permission",
                EntityId: permissionKey,
                Outcome: AuditOutcomeCatalog.Denied,
                Details: details,
                UserId: userId,
                UserName: userName,
                OccurredAtUtc: _timeProvider.GetUtcNow().UtcDateTime),
            cancellationToken);
    }
}
