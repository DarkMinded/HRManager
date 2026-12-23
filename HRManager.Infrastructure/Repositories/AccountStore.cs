using HRManager.Application.Auth;
using HRManager.Application.Common;
using HRManager.Domain.Entities;
using HRManager.Domain.Interfaces;
using HRManager.Infrastructure.Context;
using HRManager.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace HRManager.Infrastructure.Repositories;

public sealed class AuthLookupRepository : IAuthLookupRepository
{
    private readonly AppDbContext _context;

    public AuthLookupRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<IdentityProvider?> GetIdentityProviderAsync(
        string name,
        CancellationToken cancellationToken = default)
    {
        return await _context.IdentityProviders
            .FirstOrDefaultAsync(provider => provider.Name == name, cancellationToken);
    }

    public async Task<ConsentType?> GetConsentTypeAsync(
        string name,
        CancellationToken cancellationToken = default)
    {
        return await _context.ConsentTypes
            .FirstOrDefaultAsync(consentType => consentType.Name == name, cancellationToken);
    }
}

public sealed class AccountStore : IAccountStore
{
    private readonly AppDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public AccountStore(AppDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public async Task<bool> EmailExistsAsync(string email, CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByEmailAsync(email);
        return user is not null;
    }

    public async Task<AccountInfo?> FindByEmailOrUserNameAsync(
        string identifier,
        CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByEmailAsync(identifier)
            ?? await _userManager.FindByNameAsync(identifier);
        return user is null ? null : ToAccountInfo(user);
    }

    public async Task<AccountInfo?> FindByIdAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        return user is null ? null : ToAccountInfo(user);
    }

    public async Task<bool> HasPendingPasswordSetupAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        return await _context.PendingPasswordSetups
            .AnyAsync(setup => setup.UserId == userId, cancellationToken);
    }

    public async Task<bool> HasConsentAsync(
        Guid userId,
        ConsentType consentType,
        string privacyNoticeVersion,
        CancellationToken cancellationToken = default)
    {
        return await _context.UserConsents
            .AnyAsync(
                consent => consent.UserId == userId
                    && consent.ConsentTypeId == consentType.Id
                    && consent.PrivacyNoticeVersion == privacyNoticeVersion,
                cancellationToken);
    }

    public async Task<Result<Guid>> CreateAccountAsync(
        string email,
        string? displayName,
        string? password,
        bool emailConfirmed,
        CancellationToken cancellationToken = default)
    {
        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            DisplayName = displayName,
            EmailConfirmed = emailConfirmed
        };

        var result = password is null
            ? await _userManager.CreateAsync(user)
            : await _userManager.CreateAsync(user, password);
        return result.Succeeded
            ? Result.Success(user.Id)
            : Result.ValidationFailure<Guid>(result.Errors.Select(error => error.Description));
    }

    public async Task AssignRoleAsync(
        Guid userId,
        string roleName,
        CancellationToken cancellationToken = default)
    {
        var user = await GetRequiredUserAsync(userId);
        var result = await _userManager.AddToRoleAsync(user, roleName);
        if (!result.Succeeded)
        {
            var errors = string.Join("; ", result.Errors.Select(error => error.Description));
            throw new InvalidOperationException($"Failed to assign role '{roleName}': {errors}");
        }
    }

    public async Task<Guid?> FindUserByExternalIdentityAsync(
        Guid providerId,
        string subject,
        CancellationToken cancellationToken = default)
    {
        return await _context.ExternalIdentities
            .Where(identity => identity.ProviderId == providerId && identity.Subject == subject)
            .Select(identity => (Guid?)identity.UserId)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task LinkExternalIdentityAsync(
        Guid userId,
        IdentityProvider provider,
        string subject,
        CancellationToken cancellationToken = default)
    {
        await _context.ExternalIdentities.AddAsync(
            new ExternalIdentity(userId, provider, subject),
            cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task AddPendingPasswordSetupAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        await _context.PendingPasswordSetups.AddAsync(
            new PendingPasswordSetup(userId),
            cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task ClearPendingPasswordSetupAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var setup = await _context.PendingPasswordSetups
            .FirstOrDefaultAsync(item => item.UserId == userId, cancellationToken);
        if (setup is null)
            return;

        _context.PendingPasswordSetups.Remove(setup);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task RecordConsentAsync(
        Guid userId,
        ConsentType consentType,
        string privacyNoticeVersion,
        CancellationToken cancellationToken = default)
    {
        await _context.UserConsents.AddAsync(
            new UserConsent(userId, consentType, privacyNoticeVersion),
            cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<string> GeneratePasswordSetupTokenAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var user = await GetRequiredUserAsync(userId);
        return await _userManager.GeneratePasswordResetTokenAsync(user);
    }

    public async Task<Result> ResetPasswordAsync(
        Guid userId,
        string token,
        string newPassword,
        CancellationToken cancellationToken = default)
    {
        var user = await GetRequiredUserAsync(userId);
        var result = await _userManager.ResetPasswordAsync(user, token, newPassword);
        return result.Succeeded
            ? Result.Success()
            : Result.ValidationFailure(result.Errors.Select(error => error.Description));
    }

    public async Task<bool> VerifyPasswordAsync(
        Guid userId,
        string password,
        CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        return user is not null && await _userManager.CheckPasswordAsync(user, password);
    }

    public async Task<AccountExport?> ExportAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var user = await _context.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.Id == userId, cancellationToken);
        if (user is null)
            return null;

        var roles = await (
                from userRole in _context.UserRoles
                join role in _context.Roles on userRole.RoleId equals role.Id
                where userRole.UserId == userId
                select role.Name!)
            .ToListAsync(cancellationToken);

        var consents = await _context.UserConsents
            .AsNoTracking()
            .Include(consent => consent.ConsentType)
            .Where(consent => consent.UserId == userId)
            .OrderBy(consent => consent.CreatedAtUtc)
            .Select(consent => new ConsentInfo(
                consent.ConsentType.Name,
                consent.PrivacyNoticeVersion,
                consent.CreatedAtUtc))
            .ToListAsync(cancellationToken);

        var externalIdentities = await _context.ExternalIdentities
            .AsNoTracking()
            .Include(identity => identity.Provider)
            .Where(identity => identity.UserId == userId)
            .OrderBy(identity => identity.CreatedAtUtc)
            .Select(identity => new ExternalIdentityInfo(
                identity.Provider.Name,
                identity.Subject))
            .ToListAsync(cancellationToken);

        var timesheets = await _context.Timesheets
            .AsNoTracking()
            .Include(timesheet => timesheet.Status)
            .Include(timesheet => timesheet.Entries)
            .Where(timesheet => timesheet.UserId == userId)
            .OrderBy(timesheet => timesheet.WeekStartDate)
            .ToListAsync(cancellationToken);

        var timesheetExports = timesheets
            .Select(timesheet => new TimesheetExport(
                timesheet.WeekStartDate,
                timesheet.Status.Name,
                timesheet.Entries.Sum(entry => entry.Hours),
                timesheet.Entries
                    .OrderBy(entry => entry.WorkDate)
                    .Select(entry => new TimesheetEntryExport(
                        entry.WorkDate,
                        entry.Hours,
                        entry.Description))
                    .ToList()))
            .ToList();

        return new AccountExport(
            user.Id,
            user.Email ?? string.Empty,
            user.DisplayName,
            user.EmailConfirmed,
            roles,
            consents,
            externalIdentities,
            timesheetExports);
    }

    public async Task<bool> DeleteAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user is null)
            return false;

        var result = await _userManager.DeleteAsync(user);
        if (!result.Succeeded)
        {
            var errors = string.Join("; ", result.Errors.Select(error => error.Description));
            throw new InvalidOperationException($"Failed to erase account: {errors}");
        }

        return true;
    }

    private async Task<ApplicationUser> GetRequiredUserAsync(Guid userId)
    {
        return await _userManager.FindByIdAsync(userId.ToString())
            ?? throw new InvalidOperationException("Account not found.");
    }

    private static AccountInfo ToAccountInfo(ApplicationUser user) =>
        new(user.Id, user.Email ?? string.Empty, user.DisplayName, user.EmailConfirmed);
}
