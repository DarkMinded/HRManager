using HRManager.Domain.Entities;

namespace HRManager.Application.Common;

public interface IPermissionService
{
    Task<bool> HasPermissionAsync(Guid userId, string permissionKey, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<string>> GetPermissionsAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<bool> IsInGroupAsync(Guid userId, string groupName, CancellationToken cancellationToken = default);
}

public sealed record AuditLogEntry(
    string Action,
    string EntityType,
    string? EntityId,
    string Outcome,
    string? Details,
    Guid? UserId,
    string? UserName,
    DateTime OccurredAtUtc);

public interface IAuditWriter
{
    Task WriteAsync(AuditLogEntry entry, CancellationToken cancellationToken = default);
}

public interface IUnitOfWork
{
    Task<T> ExecuteInTransactionAsync<T>(
        Func<CancellationToken, Task<T>> operation,
        CancellationToken cancellationToken = default);
}
