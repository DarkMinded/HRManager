using HRManager.Application.Common;
using MediatR;

namespace HRManager.Application.Security;

public sealed class UpdateGroupPermissionsCommand
    : IRequest<Result>, IRequireAdminGroup, IValidatable, IAuditedRequest, ITransactionalRequest
{
    public Guid GroupId { get; set; }
    public IReadOnlyList<string> PermissionKeys { get; set; } = [];

    public string AuditAction => "permissions.group.update";
    public string EntityType => "PermissionGroup";

    public IReadOnlyList<ResultError> Validate(DateTime utcNow)
    {
        var errors = new List<ResultError>();
        if (GroupId == Guid.Empty)
            errors.Add(new ResultError(ResultErrorType.Validation, "Group identifier is required."));

        if (PermissionKeys.Any(string.IsNullOrWhiteSpace))
            errors.Add(new ResultError(ResultErrorType.Validation, "Permission key is required."));

        return errors;
    }
}

public sealed class UpdateGroupPermissionsHandler
    : IRequestHandler<UpdateGroupPermissionsCommand, Result>
{
    private readonly IPermissionGroupStore _store;

    public UpdateGroupPermissionsHandler(IPermissionGroupStore store)
    {
        _store = store;
    }

    public async Task<Result> Handle(
        UpdateGroupPermissionsCommand request,
        CancellationToken cancellationToken)
    {
        var snapshot = await _store.GetSnapshotAsync(cancellationToken);
        var group = snapshot.Groups.FirstOrDefault(item => item.GroupId == request.GroupId);
        if (group is null)
            return Result.NotFound("Group not found.");

        if (string.Equals(group.Name, PermissionCatalog.AdminRole, StringComparison.Ordinal))
        {
            return Result.Failure(new ResultError(
                ResultErrorType.Conflict,
                "Administrators group always has all permissions."));
        }

        var permissionKeys = request.PermissionKeys
            .Select(key => key.Trim())
            .Distinct(StringComparer.Ordinal)
            .ToList();
        var knownKeys = snapshot.Permissions
            .Select(permission => permission.Key)
            .ToHashSet(StringComparer.Ordinal);
        var errors = permissionKeys
            .Where(key => !knownKeys.Contains(key))
            .Select(key => new ResultError(
                ResultErrorType.Validation,
                $"Permission '{key}' was not found."))
            .ToList();
        if (errors.Count > 0)
            return Result.Failure(errors);

        return await _store.UpdateGroupPermissionsAsync(group.GroupId, permissionKeys, cancellationToken);
    }
}
