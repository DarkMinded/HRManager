using HRManager.Application.Common;
using MediatR;

namespace HRManager.Application.Auth;

public sealed class CompletePasswordSetupCommand
    : IRequest<Result<Guid>>, IValidatable, IAuditedRequest, ITransactionalRequest
{
    public string Email { get; set; } = string.Empty;
    public string Token { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string ConfirmPassword { get; set; } = string.Empty;

    public string AuditAction => "auth.password.setup";
    public string EntityType => "Account";

    public IReadOnlyList<ResultError> Validate(DateTime utcNow)
    {
        var errors = new List<ResultError>();
        AuthValidation.AddEmailError(errors, Email);
        if (string.IsNullOrWhiteSpace(Token))
            errors.Add(new ResultError(ResultErrorType.Validation, "Password setup token is required."));
        AuthValidation.AddPasswordErrors(errors, Password, ConfirmPassword);
        return errors;
    }
}

public sealed class CompletePasswordSetupHandler
    : IRequestHandler<CompletePasswordSetupCommand, Result<Guid>>
{
    private readonly IAccountStore _accounts;

    public CompletePasswordSetupHandler(IAccountStore accounts)
    {
        _accounts = accounts;
    }

    public async Task<Result<Guid>> Handle(
        CompletePasswordSetupCommand request,
        CancellationToken cancellationToken)
    {
        var account = await _accounts.FindByEmailOrUserNameAsync(
            request.Email.Trim(),
            cancellationToken);
        if (account is null)
            return Result.Failure<Guid>(
                new ResultError(ResultErrorType.NotFound, "Account not found."));

        if (!await _accounts.HasPendingPasswordSetupAsync(account.UserId, cancellationToken))
        {
            return Result.Failure<Guid>(
                new ResultError(
                    ResultErrorType.Conflict,
                    "Password setup is not pending for this account."));
        }

        var reset = await _accounts.ResetPasswordAsync(
            account.UserId,
            request.Token,
            request.Password,
            cancellationToken);
        if (!reset.IsSuccess)
            return Result.Failure<Guid>(reset.Errors);

        await _accounts.ClearPendingPasswordSetupAsync(account.UserId, cancellationToken);
        return Result.Success(account.UserId);
    }
}
