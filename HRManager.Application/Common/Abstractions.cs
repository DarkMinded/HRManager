using System.Diagnostics.CodeAnalysis;
using System.Security.Claims;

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

public interface IRequireAdminGroup;

public interface IAuditedRequest
{
    string AuditAction { get; }
    string EntityType { get; }
}

public interface ITransactionalRequest;

public sealed record CurrentUserInfo(Guid? UserId, string? UserName, bool IsAuthenticated)
{
    public static CurrentUserInfo Anonymous { get; } = new(null, null, false);

    public static CurrentUserInfo FromPrincipal(ClaimsPrincipal? principal)
    {
        if (principal is null)
            return Anonymous;

        var value = principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return new CurrentUserInfo(
            Guid.TryParse(value, out var userId) ? userId : null,
            principal.Identity?.Name,
            principal.Identity?.IsAuthenticated == true);
    }
}

public interface ICurrentUser
{
    Task<CurrentUserInfo> GetCurrentUserAsync(CancellationToken cancellationToken = default);
}
