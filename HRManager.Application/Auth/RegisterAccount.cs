using HRManager.Application.Common;
using HRManager.Application.Security;
using HRManager.Domain.Interfaces;
using MediatR;

namespace HRManager.Application.Auth;

public sealed class RegisterAccountCommand
    : IRequest<Result<Guid>>, IValidatable, IAuditedRequest, ITransactionalRequest
{
    public string Email { get; set; } = string.Empty;
    public string? DisplayName { get; set; }
    public string Password { get; set; } = string.Empty;
    public string ConfirmPassword { get; set; } = string.Empty;
    public bool PrivacyNoticeAccepted { get; set; }
    public string PrivacyNoticeVersion { get; set; } = string.Empty;

    public string AuditAction => "auth.register";
    public string EntityType => "Account";

    public IReadOnlyList<ResultError> Validate(DateTime utcNow)
    {
        var errors = new List<ResultError>();
        AuthValidation.AddEmailError(errors, Email);
        AuthValidation.AddDisplayNameError(errors, DisplayName);
        AuthValidation.AddPasswordErrors(errors, Password, ConfirmPassword);
        AuthValidation.AddConsentErrors(errors, PrivacyNoticeAccepted, PrivacyNoticeVersion);
        return errors;
    }
}

public sealed class RegisterAccountHandler : IRequestHandler<RegisterAccountCommand, Result<Guid>>
{
    private readonly IAccountStore _accounts;
    private readonly IAuthLookupRepository _lookups;

    public RegisterAccountHandler(IAccountStore accounts, IAuthLookupRepository lookups)
    {
        _accounts = accounts;
        _lookups = lookups;
    }

    public async Task<Result<Guid>> Handle(
        RegisterAccountCommand request,
        CancellationToken cancellationToken)
    {
        var email = request.Email.Trim();
        if (await _accounts.EmailExistsAsync(email, cancellationToken))
            return Result.Failure<Guid>(
                new ResultError(ResultErrorType.Conflict, "An account with this email already exists."));

        var consentType = await _lookups.GetConsentTypeAsync(
            ConsentTypeCatalog.PrivacyNotice,
            cancellationToken)
            ?? throw new InvalidOperationException("Privacy notice consent type is not seeded.");

        var displayName = string.IsNullOrWhiteSpace(request.DisplayName)
            ? null
            : request.DisplayName.Trim();

        var created = await _accounts.CreateAccountAsync(
            email,
            displayName,
            request.Password,
            emailConfirmed: false,
            cancellationToken);
        if (!created.IsSuccess)
            return Result.Failure<Guid>(created.Errors);

        var userId = created.Value;
        await _accounts.RecordConsentAsync(
            userId,
            consentType,
            PrivacyNoticeCatalog.CurrentVersion,
            cancellationToken);
        await _accounts.AssignRoleAsync(userId, PermissionCatalog.ProspectRole, cancellationToken);

        return Result.Success(userId);
    }
}
