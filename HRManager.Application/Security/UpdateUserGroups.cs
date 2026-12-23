using HRManager.Application.Common;
using MediatR;

namespace HRManager.Application.Security;

public sealed class UpdateUserGroupsCommand
    : IRequest<Result>, IRequireAdminGroup, IValidatable, IAuditedRequest, ITransactionalRequest
{
    public Guid UserId { get; set; }
    public IReadOnlyList<Guid> GroupIds { get; set; } = [];

    public string AuditAction => "permissions.user-groups.update";
    public string EntityType => "Account";

    public IReadOnlyList<ResultError> Validate(DateTime utcNow)
    {
        var errors = new List<ResultError>();
        if (UserId == Guid.Empty)
            errors.Add(new ResultError(ResultErrorType.Validation, "Account identifier is required."));

        if (GroupIds.Any(groupId => groupId == Guid.Empty))
            errors.Add(new ResultError(ResultErrorType.Validation, "Group identifier is required."));

        return errors;
    }
}

public sealed class UpdateUserGroupsHandler
    : IRequestHandler<UpdateUserGroupsCommand, Result>
{
    private readonly IPermissionGroupStore _store;

    public UpdateUserGroupsHandler(IPermissionGroupStore store)
    {
        _store = store;
    }

    public async Task<Result> Handle(
        UpdateUserGroupsCommand request,
        CancellationToken cancellationToken)
    {
        var snapshot = await _store.GetSnapshotAsync(cancellationToken);
        var account = snapshot.Users.FirstOrDefault(user => user.UserId == request.UserId);
        if (account is null)
            return Result.NotFound("Account not found.");

        var groupIds = request.GroupIds.Distinct().ToList();
        var knownGroupIds = snapshot.Groups
            .Select(group => group.GroupId)
            .ToHashSet();
        var errors = groupIds
            .Where(groupId => !knownGroupIds.Contains(groupId))
            .Select(groupId => new ResultError(
                ResultErrorType.Validation,
                $"Group '{groupId}' was not found."))
            .ToList();
        if (errors.Count > 0)
            return Result.Failure(errors);

        var adminGroup = snapshot.Groups.FirstOrDefault(
            group => string.Equals(group.Name, PermissionCatalog.AdminRole, StringComparison.Ordinal))
            ?? throw new InvalidOperationException("Administrators group is not seeded.");
        var wasAdmin = account.GroupIds.Contains(adminGroup.GroupId);
        var remainsAdmin = groupIds.Contains(adminGroup.GroupId);
        if (wasAdmin && !remainsAdmin)
        {
            var adminCount = snapshot.Users.Count(user => user.GroupIds.Contains(adminGroup.GroupId));
            if (adminCount <= 1)
            {
                return Result.Failure(new ResultError(
                    ResultErrorType.Conflict,
                    "At least one administrator is required."));
            }
        }

        return await _store.UpdateUserGroupsAsync(account.UserId, groupIds, cancellationToken);
    }
}
