using HRManager.Application.Security;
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
        var requiredPermission = request as IRequirePermission;
        var requiresAdmin = request is IRequireAdminGroup;
        if (requiredPermission is null && !requiresAdmin)
            return await next(cancellationToken);

        var currentUser = await _currentUser.GetCurrentUserAsync(cancellationToken);
        if (!currentUser.IsAuthenticated || currentUser.UserId is not Guid userId)
        {
            return await DenyAsync<TResponse>(
                requiredPermission?.PermissionKey ?? PermissionCatalog.AdminRole,
                null,
                currentUser.UserName,
                "Authentication required.",
                ResultErrorType.Unauthorized,
                cancellationToken);
        }

        if (requiresAdmin
            && !await _permissionService.IsInGroupAsync(userId, PermissionCatalog.AdminRole, cancellationToken))
        {
            return await DenyAsync<TResponse>(
                PermissionCatalog.AdminRole,
                userId,
                currentUser.UserName,
                "Administrators group is required.",
                ResultErrorType.Forbidden,
                cancellationToken);
        }

        if (requiredPermission is not null
            && !await _permissionService.HasPermissionAsync(
                userId,
                requiredPermission.PermissionKey,
                cancellationToken))
        {
            return await DenyAsync<TResponse>(
                requiredPermission.PermissionKey,
                userId,
                currentUser.UserName,
                $"Permission '{requiredPermission.PermissionKey}' is required.",
                ResultErrorType.Forbidden,
                cancellationToken);
        }

        return await next(cancellationToken);
    }

    private async Task<TDenied> DenyAsync<TDenied>(
        string entityId,
        Guid? userId,
        string? userName,
        string details,
        ResultErrorType errorType,
        CancellationToken cancellationToken)
        where TDenied : Result
    {
        await _auditWriter.WriteAsync(
            new AuditLogEntry(
                Action: "authorization.denied",
                EntityType: "Permission",
                EntityId: entityId,
                Outcome: AuditOutcomeCatalog.Denied,
                Details: details,
                UserId: userId,
                UserName: userName,
                OccurredAtUtc: _timeProvider.GetUtcNow().UtcDateTime),
            cancellationToken);

        return Result.CreateFailure<TDenied>([new ResultError(errorType, details)]);
    }
}
