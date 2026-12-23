using HRManager.Application.Common;
using HRManager.Application.Security;
using MediatR;

namespace HRManager.Application.Auth;

public sealed class ExportMyDataQuery
    : IRequest<Result<AccountExport>>, IRequirePermission, IAuditedRequest
{
    public string PermissionKey => PermissionCatalog.AccountsRead;
    public string AuditAction => "accounts.export";
    public string EntityType => "Account";
}

public sealed class ExportMyDataHandler : IRequestHandler<ExportMyDataQuery, Result<AccountExport>>
{
    private readonly ICurrentUser _currentUser;
    private readonly IAccountStore _accounts;

    public ExportMyDataHandler(ICurrentUser currentUser, IAccountStore accounts)
    {
        _currentUser = currentUser;
        _accounts = accounts;
    }

    public async Task<Result<AccountExport>> Handle(
        ExportMyDataQuery request,
        CancellationToken cancellationToken)
    {
        var currentUser = await _currentUser.GetCurrentUserAsync(cancellationToken);
        if (currentUser.UserId is not Guid userId)
            return Result.Failure<AccountExport>(
                new ResultError(ResultErrorType.Unauthorized, "Authentication required."));

        var export = await _accounts.ExportAsync(userId, cancellationToken);
        return export is null
            ? Result.Failure<AccountExport>(
                new ResultError(ResultErrorType.NotFound, "Account not found."))
            : Result.Success(export);
    }
}
