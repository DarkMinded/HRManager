using System.Diagnostics.CodeAnalysis;

namespace HRManager.Application.Common;

public interface IValidatable
{
    IReadOnlyList<ResultError> Validate(DateTime utcNow);
}

[SuppressMessage("Naming", "CA1711:Identifiers should not have incorrect suffix", Justification = "Marks a request that requires a permission.")]
public interface IRequirePermission
{
    string PermissionKey { get; }
}

public interface IAuditedRequest
{
    string AuditAction { get; }
    string EntityType { get; }
}

public interface ITransactionalRequest;

public interface ICurrentUser
{
    Guid? UserId { get; }
    string? UserName { get; }
    bool IsAuthenticated { get; }
}
