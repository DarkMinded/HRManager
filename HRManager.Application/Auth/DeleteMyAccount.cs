using HRManager.Application.Common;
using HRManager.Application.Security;
using MediatR;

namespace HRManager.Application.Auth;

public sealed class DeleteMyAccountCommand
    : IRequest<Result>, IRequirePermission, IAuditedRequest, ITransactionalRequest
{
    public string PermissionKey => PermissionCatalog.AccountsExecute;
    public string AuditAction => "accounts.erase";
    public string EntityType => "Account";
}

public sealed class DeleteMyAccountHandler : IRequestHandler<DeleteMyAccountCommand, Result>
{
    private readonly ICurrentUser _currentUser;
    private readonly IAccountStore _accounts;

    public DeleteMyAccountHandler(ICurrentUser currentUser, IAccountStore accounts)
    {
        _currentUser = currentUser;
        _accounts = accounts;
    }

    public async Task<Result> Handle(DeleteMyAccountCommand request, CancellationToken cancellationToken)
    {
        var currentUser = await _currentUser.GetCurrentUserAsync(cancellationToken);
        if (currentUser.UserId is not Guid userId)
            return Result.Unauthorized("Authentication required.");

        return await _accounts.DeleteAsync(userId, cancellationToken)
            ? Result.Success()
            : Result.NotFound("Account not found.");
    }
}
