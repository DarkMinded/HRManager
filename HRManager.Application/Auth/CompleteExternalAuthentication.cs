using HRManager.Application.Common;
using HRManager.Application.Security;
using HRManager.Domain.Interfaces;
using MediatR;

namespace HRManager.Application.Auth;

public sealed class CompleteExternalAuthenticationCommand
    : IRequest<Result<ExternalAuthResult>>, IValidatable, IAuditedRequest, ITransactionalRequest
{
    public string Provider { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? DisplayName { get; set; }
    public bool EmailVerified { get; set; }
    public bool PrivacyNoticeAccepted { get; set; }
    public string PrivacyNoticeVersion { get; set; } = string.Empty;

    public string AuditAction => "auth.external";
    public string EntityType => "Account";

    public IReadOnlyList<ResultError> Validate(DateTime utcNow)
    {
        var errors = new List<ResultError>();
        if (string.IsNullOrWhiteSpace(Provider))
            errors.Add(new ResultError(ResultErrorType.Validation, "Identity provider is required."));
        if (string.IsNullOrWhiteSpace(Subject))
            errors.Add(new ResultError(ResultErrorType.Validation, "External identity subject is required."));
        AuthValidation.AddEmailError(errors, Email);
        AuthValidation.AddDisplayNameError(errors, DisplayName);

        if (PrivacyNoticeAccepted
            && !string.Equals(
                PrivacyNoticeVersion,
                PrivacyNoticeCatalog.CurrentVersion,
                StringComparison.Ordinal))
        {
            errors.Add(new ResultError(
                ResultErrorType.Validation,
                $"Privacy notice version must be '{PrivacyNoticeCatalog.CurrentVersion}'."));
        }

        return errors;
    }
}

public sealed class CompleteExternalAuthenticationHandler
    : IRequestHandler<CompleteExternalAuthenticationCommand, Result<ExternalAuthResult>>
{
    private readonly IAccountStore _accounts;
    private readonly IAuthLookupRepository _lookups;

    public CompleteExternalAuthenticationHandler(IAccountStore accounts, IAuthLookupRepository lookups)
    {
        _accounts = accounts;
        _lookups = lookups;
    }

    public async Task<Result<ExternalAuthResult>> Handle(
        CompleteExternalAuthenticationCommand request,
        CancellationToken cancellationToken)
    {
        var providerName = IdentityProviderCatalog.Normalize(request.Provider);
        if (providerName is null)
            return Result.ValidationFailure<ExternalAuthResult>(["Unsupported identity provider."]);

        var provider = await _lookups.GetIdentityProviderAsync(providerName, cancellationToken)
            ?? throw new InvalidOperationException("Identity provider lookup is not seeded.");

        var subject = request.Subject.Trim();
        var linkedUserId = await _accounts.FindUserByExternalIdentityAsync(
            provider.Id,
            subject,
            cancellationToken);
        if (linkedUserId.HasValue)
        {
            var linkedAccount = await _accounts.FindByIdAsync(linkedUserId.Value, cancellationToken);
            return linkedAccount is null
                ? Result.Failure<ExternalAuthResult>(
                    new ResultError(ResultErrorType.NotFound, "Linked account was not found."))
                : await BuildResultAsync(linkedAccount, cancellationToken);
        }

        var email = request.Email.Trim();
        var consentType = await _lookups.GetConsentTypeAsync(
            ConsentTypeCatalog.PrivacyNotice,
            cancellationToken)
            ?? throw new InvalidOperationException("Privacy notice consent type is not seeded.");

        var existing = await _accounts.FindByEmailOrUserNameAsync(email, cancellationToken);
        if (existing is not null)
        {
            if (!request.EmailVerified)
            {
                return Result.Failure<ExternalAuthResult>(
                    new ResultError(
                        ResultErrorType.Conflict,
                        "External email could not be verified for account linking."));
            }

            var hasCurrentConsent = await _accounts.HasConsentAsync(
                existing.UserId,
                consentType,
                PrivacyNoticeCatalog.CurrentVersion,
                cancellationToken);
            if (!hasCurrentConsent)
            {
                if (!IsCurrentConsent(request))
                {
                    return Result.Failure<ExternalAuthResult>(
                        new ResultError(
                            ResultErrorType.Forbidden,
                            "Accept the current privacy notice to link this sign-in."));
                }

                await _accounts.RecordConsentAsync(
                    existing.UserId,
                    consentType,
                    PrivacyNoticeCatalog.CurrentVersion,
                    cancellationToken);
            }

            await _accounts.LinkExternalIdentityAsync(
                existing.UserId,
                provider,
                subject,
                cancellationToken);
            return await BuildResultAsync(existing, cancellationToken);
        }

        if (!IsCurrentConsent(request))
        {
            return Result.ValidationFailure<ExternalAuthResult>(
                ["Privacy notice consent is required for registration."]);
        }

        var displayName = string.IsNullOrWhiteSpace(request.DisplayName)
            ? null
            : request.DisplayName.Trim();
        var created = await _accounts.CreateAccountAsync(
            email,
            displayName,
            password: null,
            emailConfirmed: request.EmailVerified,
            cancellationToken);
        if (!created.IsSuccess)
            return Result.Failure<ExternalAuthResult>(created.Errors);

        var userId = created.Value;
        await _accounts.AddPendingPasswordSetupAsync(userId, cancellationToken);
        await _accounts.LinkExternalIdentityAsync(userId, provider, subject, cancellationToken);
        await _accounts.RecordConsentAsync(
            userId,
            consentType,
            PrivacyNoticeCatalog.CurrentVersion,
            cancellationToken);
        await _accounts.AssignRoleAsync(userId, PermissionCatalog.ProspectRole, cancellationToken);
        var token = await _accounts.GeneratePasswordSetupTokenAsync(userId, cancellationToken);

        return Result.Success(new ExternalAuthResult(userId, email, true, token));
    }

    private static bool IsCurrentConsent(CompleteExternalAuthenticationCommand request) =>
        request.PrivacyNoticeAccepted
        && string.Equals(
            request.PrivacyNoticeVersion,
            PrivacyNoticeCatalog.CurrentVersion,
            StringComparison.Ordinal);

    private async Task<Result<ExternalAuthResult>> BuildResultAsync(
        AccountInfo account,
        CancellationToken cancellationToken)
    {
        if (await _accounts.HasPendingPasswordSetupAsync(account.UserId, cancellationToken))
        {
            var token = await _accounts.GeneratePasswordSetupTokenAsync(account.UserId, cancellationToken);
            return Result.Success(new ExternalAuthResult(account.UserId, account.Email, true, token));
        }

        return Result.Success(new ExternalAuthResult(account.UserId, account.Email, false, null));
    }
}
