using HRManager.Application.Common;
using MediatR;

namespace HRManager.Application.Auth;

public sealed class LoginCommand
    : IRequest<Result<Guid>>, IValidatable, IAuditedRequest
{
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;

    public string AuditAction => "auth.login";
    public string EntityType => "Account";

    public IReadOnlyList<ResultError> Validate(DateTime utcNow)
    {
        var errors = new List<ResultError>();
        AuthValidation.AddEmailError(errors, Email);
        if (string.IsNullOrWhiteSpace(Password))
            errors.Add(new ResultError(ResultErrorType.Validation, "Password is required."));
        return errors;
    }
}

public sealed class LoginHandler : IRequestHandler<LoginCommand, Result<Guid>>
{
    private readonly IAccountStore _accounts;

    public LoginHandler(IAccountStore accounts)
    {
        _accounts = accounts;
    }

    public async Task<Result<Guid>> Handle(LoginCommand request, CancellationToken cancellationToken)
    {
        var account = await _accounts.FindByEmailOrUserNameAsync(
            request.Email.Trim(),
            cancellationToken);
        if (account is null)
            return Result.Failure<Guid>(new ResultError(ResultErrorType.Unauthorized, "Invalid email or password."));

        if (await _accounts.HasPendingPasswordSetupAsync(account.UserId, cancellationToken))
            return Result.Failure<Guid>(new ResultError(ResultErrorType.Forbidden, "Password setup is required before signing in."));

        if (!await _accounts.VerifyPasswordAsync(account.UserId, request.Password, cancellationToken))
            return Result.Failure<Guid>(new ResultError(ResultErrorType.Unauthorized, "Invalid email or password."));

        return Result.Success(account.UserId);
    }
}
