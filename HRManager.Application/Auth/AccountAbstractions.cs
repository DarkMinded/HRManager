using HRManager.Application.Common;
using HRManager.Domain.Entities;

namespace HRManager.Application.Auth;

public sealed record AccountInfo(Guid UserId, string Email, string? DisplayName, bool EmailConfirmed);

public sealed record ExternalIdentityInfo(string Provider, string Subject);

public sealed record ConsentInfo(string Type, string Version, DateTime AcceptedAtUtc);

public sealed record TimesheetEntryExport(DateTime WorkDate, decimal Hours, string Description);

public sealed record TimesheetExport(
    DateTime WeekStartDate,
    string Status,
    decimal TotalHours,
    IReadOnlyList<TimesheetEntryExport> Entries);

public sealed record AccountExport(
    Guid UserId,
    string Email,
    string? DisplayName,
    bool EmailConfirmed,
    IReadOnlyList<string> Roles,
    IReadOnlyList<ConsentInfo> Consents,
    IReadOnlyList<ExternalIdentityInfo> ExternalIdentities,
    IReadOnlyList<TimesheetExport> Timesheets);

public sealed record ExternalAuthResult(
    Guid UserId,
    string Email,
    bool RequiresPasswordSetup,
    string? PasswordSetupToken);

public interface IAccountStore
{
    Task<bool> EmailExistsAsync(string email, CancellationToken cancellationToken = default);

    Task<AccountInfo?> FindByEmailOrUserNameAsync(
        string identifier,
        CancellationToken cancellationToken = default);

    Task<AccountInfo?> FindByIdAsync(Guid userId, CancellationToken cancellationToken = default);

    Task<bool> HasPendingPasswordSetupAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<bool> HasConsentAsync(
        Guid userId,
        ConsentType consentType,
        string privacyNoticeVersion,
        CancellationToken cancellationToken = default);

    Task<Result<Guid>> CreateAccountAsync(
        string email,
        string? displayName,
        string? password,
        bool emailConfirmed,
        CancellationToken cancellationToken = default);

    Task AssignRoleAsync(
        Guid userId,
        string roleName,
        CancellationToken cancellationToken = default);

    Task<Guid?> FindUserByExternalIdentityAsync(
        Guid providerId,
        string subject,
        CancellationToken cancellationToken = default);

    Task LinkExternalIdentityAsync(
        Guid userId,
        IdentityProvider provider,
        string subject,
        CancellationToken cancellationToken = default);

    Task AddPendingPasswordSetupAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task ClearPendingPasswordSetupAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task RecordConsentAsync(
        Guid userId,
        ConsentType consentType,
        string privacyNoticeVersion,
        CancellationToken cancellationToken = default);

    Task<string> GeneratePasswordSetupTokenAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<Result> ResetPasswordAsync(
        Guid userId,
        string token,
        string newPassword,
        CancellationToken cancellationToken = default);

    Task<bool> VerifyPasswordAsync(
        Guid userId,
        string password,
        CancellationToken cancellationToken = default);

    Task<AccountExport?> ExportAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<bool> DeleteAsync(
        Guid userId,
        CancellationToken cancellationToken = default);
}
