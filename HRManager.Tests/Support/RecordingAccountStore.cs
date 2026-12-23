using HRManager.Application.Auth;
using HRManager.Application.Common;
using HRManager.Domain.Entities;
using HRManager.Domain.Interfaces;

namespace HRManager.Tests.Support;

internal sealed class StoredAccount
{
    public StoredAccount(Guid userId, string email, string? password, string? displayName, bool emailConfirmed)
    {
        UserId = userId;
        Email = email;
        Password = password;
        DisplayName = displayName;
        EmailConfirmed = emailConfirmed;
    }

    public Guid UserId { get; }
    public string Email { get; set; }
    public string? DisplayName { get; set; }
    public bool EmailConfirmed { get; set; }
    public string? Password { get; set; }
    public List<string> Roles { get; } = [];
}

internal sealed record StoredExternalIdentity(
    Guid UserId,
    Guid ProviderId,
    string ProviderName,
    string Subject);

internal sealed record StoredConsent(
    Guid UserId,
    Guid ConsentTypeId,
    string TypeName,
    string Version,
    DateTime AcceptedAtUtc);

internal sealed class RecordingAccountStore : IAccountStore
{
    private readonly Dictionary<Guid, string> _setupTokens = [];
    private int _tokenCounter;

    public List<StoredAccount> Accounts { get; } = [];
    public List<StoredExternalIdentity> ExternalIdentities { get; } = [];
    public List<StoredConsent> Consents { get; } = [];
    public HashSet<Guid> PendingSetups { get; } = [];
    public List<Guid> DeletedAccountIds { get; } = [];
    public List<TimesheetExport> TimesheetExports { get; } = [];
    public Result<Guid>? NextCreateResult { get; set; }

    public StoredAccount AddAccount(
        string email,
        string? password,
        string? displayName = null,
        bool emailConfirmed = true,
        Guid? userId = null)
    {
        var account = new StoredAccount(
            userId ?? Guid.NewGuid(),
            email,
            password,
            displayName,
            emailConfirmed);
        Accounts.Add(account);
        return account;
    }

    public Task<bool> EmailExistsAsync(string email, CancellationToken cancellationToken = default) =>
        Task.FromResult(Accounts.Any(account =>
            string.Equals(account.Email, email, StringComparison.OrdinalIgnoreCase)));

    public Task<AccountInfo?> FindByEmailOrUserNameAsync(
        string identifier,
        CancellationToken cancellationToken = default)
    {
        var account = Accounts.FirstOrDefault(item =>
            string.Equals(item.Email, identifier, StringComparison.OrdinalIgnoreCase));
        return Task.FromResult(account is null ? null : ToInfo(account));
    }

    public Task<AccountInfo?> FindByIdAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var account = Accounts.FirstOrDefault(item => item.UserId == userId);
        return Task.FromResult(account is null ? null : ToInfo(account));
    }

    public Task<bool> HasPendingPasswordSetupAsync(
        Guid userId,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(PendingSetups.Contains(userId));

    public Task<bool> HasConsentAsync(
        Guid userId,
        ConsentType consentType,
        string privacyNoticeVersion,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(Consents.Any(consent =>
            consent.UserId == userId
            && consent.ConsentTypeId == consentType.Id
            && consent.Version == privacyNoticeVersion));

    public Task<Result<Guid>> CreateAccountAsync(
        string email,
        string? displayName,
        string? password,
        bool emailConfirmed,
        CancellationToken cancellationToken = default)
    {
        if (NextCreateResult is not null)
            return Task.FromResult(NextCreateResult);

        var account = AddAccount(email, password, displayName, emailConfirmed);
        return Task.FromResult(Result.Success(account.UserId));
    }

    public Task AssignRoleAsync(
        Guid userId,
        string roleName,
        CancellationToken cancellationToken = default)
    {
        var account = Accounts.FirstOrDefault(item => item.UserId == userId)
            ?? throw new InvalidOperationException("Account not found.");
        if (!account.Roles.Contains(roleName, StringComparer.Ordinal))
            account.Roles.Add(roleName);
        return Task.CompletedTask;
    }

    public Task<Guid?> FindUserByExternalIdentityAsync(
        Guid providerId,
        string subject,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(ExternalIdentities
            .Where(identity => identity.ProviderId == providerId && identity.Subject == subject)
            .Select(identity => (Guid?)identity.UserId)
            .FirstOrDefault());

    public Task LinkExternalIdentityAsync(
        Guid userId,
        IdentityProvider provider,
        string subject,
        CancellationToken cancellationToken = default)
    {
        ExternalIdentities.Add(new StoredExternalIdentity(
            userId,
            provider.Id,
            provider.Name,
            subject));
        return Task.CompletedTask;
    }

    public Task AddPendingPasswordSetupAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        PendingSetups.Add(userId);
        return Task.CompletedTask;
    }

    public Task ClearPendingPasswordSetupAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        PendingSetups.Remove(userId);
        _setupTokens.Remove(userId);
        return Task.CompletedTask;
    }

    public Task RecordConsentAsync(
        Guid userId,
        ConsentType consentType,
        string privacyNoticeVersion,
        CancellationToken cancellationToken = default)
    {
        Consents.Add(new StoredConsent(
            userId,
            consentType.Id,
            consentType.Name,
            privacyNoticeVersion,
            TestApplicationHost.UtcNow.UtcDateTime));
        return Task.CompletedTask;
    }

    public Task<string> GeneratePasswordSetupTokenAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        if (!Accounts.Any(item => item.UserId == userId))
            throw new InvalidOperationException("Account not found.");

        _tokenCounter++;
        var token = $"setup-token-{userId:N}-{_tokenCounter}";
        _setupTokens[userId] = token;
        return Task.FromResult(token);
    }

    public Task<Result> ResetPasswordAsync(
        Guid userId,
        string token,
        string newPassword,
        CancellationToken cancellationToken = default)
    {
        if (!_setupTokens.TryGetValue(userId, out var expected)
            || !string.Equals(expected, token, StringComparison.Ordinal))
        {
            return Task.FromResult(Result.ValidationFailure(["Invalid or expired password setup token."]));
        }

        var account = Accounts.FirstOrDefault(item => item.UserId == userId);
        if (account is null)
            return Task.FromResult(Result.Failure(new ResultError(ResultErrorType.NotFound, "Account not found.")));

        account.Password = newPassword;
        _setupTokens.Remove(userId);
        return Task.FromResult(Result.Success());
    }

    public Task<bool> VerifyPasswordAsync(
        Guid userId,
        string password,
        CancellationToken cancellationToken = default)
    {
        var account = Accounts.FirstOrDefault(item => item.UserId == userId);
        return Task.FromResult(account is not null
            && string.Equals(account.Password, password, StringComparison.Ordinal));
    }

    public Task<AccountExport?> ExportAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var account = Accounts.FirstOrDefault(item => item.UserId == userId);
        if (account is null)
            return Task.FromResult<AccountExport?>(null);

        var export = new AccountExport(
            account.UserId,
            account.Email,
            account.DisplayName,
            account.EmailConfirmed,
            account.Roles.ToList(),
            Consents
                .Where(consent => consent.UserId == userId)
                .Select(consent => new ConsentInfo(
                    consent.TypeName,
                    consent.Version,
                    consent.AcceptedAtUtc))
                .ToList(),
            ExternalIdentities
                .Where(identity => identity.UserId == userId)
                .Select(identity => new ExternalIdentityInfo(
                    identity.ProviderName,
                    identity.Subject))
                .ToList(),
            TimesheetExports.ToList());
        return Task.FromResult<AccountExport?>(export);
    }

    public Task<bool> DeleteAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var account = Accounts.FirstOrDefault(item => item.UserId == userId);
        if (account is null)
            return Task.FromResult(false);

        Accounts.Remove(account);
        Consents.RemoveAll(consent => consent.UserId == userId);
        ExternalIdentities.RemoveAll(identity => identity.UserId == userId);
        PendingSetups.Remove(userId);
        _setupTokens.Remove(userId);
        DeletedAccountIds.Add(userId);
        return Task.FromResult(true);
    }

    public void SetSetupToken(Guid userId, string token) => _setupTokens[userId] = token;

    private static AccountInfo ToInfo(StoredAccount account) =>
        new(account.UserId, account.Email, account.DisplayName, account.EmailConfirmed);
}
