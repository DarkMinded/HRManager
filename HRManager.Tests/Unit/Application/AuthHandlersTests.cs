using HRManager.Application.Auth;
using HRManager.Application.Common;
using HRManager.Application.Security;
using HRManager.Tests.Support;

namespace HRManager.Tests.Unit.Application;

[Trait("Category", "Unit")]
public class AuthHandlersTests
{
    [Fact]
    public async Task RegisterValidatesInputCreatesAccountAndRecordsConsent()
    {
        using var host = new TestApplicationHost();
        var command = new RegisterAccountCommand
        {
            Email = "bad email",
            DisplayName = new string('x', 101),
            Password = "short",
            ConfirmPassword = "other",
            PrivacyNoticeAccepted = false,
            PrivacyNoticeVersion = "wrong"
        };
        var validation = command.Validate(TestApplicationHost.UtcNow.UtcDateTime);
        Assert.Contains("Email address is invalid.", validation.Select(error => error.Message));
        Assert.Contains("Display name must be at most 100 characters.", validation.Select(error => error.Message));
        Assert.Contains("Password must be at least 8 characters.", validation.Select(error => error.Message));
        Assert.Contains("Passwords do not match.", validation.Select(error => error.Message));
        Assert.Contains("Privacy notice consent is required.", validation.Select(error => error.Message));

        var acceptedWrongVersion = new RegisterAccountCommand
        {
            Email = "new@example.com",
            Password = "Password1!",
            ConfirmPassword = "Password1!",
            PrivacyNoticeAccepted = true,
            PrivacyNoticeVersion = "old"
        }.Validate(TestApplicationHost.UtcNow.UtcDateTime);
        Assert.Contains(
            $"Privacy notice version must be '{PrivacyNoticeCatalog.CurrentVersion}'.",
            acceptedWrongVersion.Select(error => error.Message));

        var invalid = await host.Mediator.Send(command, TestContext.Current.CancellationToken);
        Assert.False(invalid.IsSuccess);
        Assert.Equal(5, invalid.Errors.Count);
        Assert.All(invalid.Errors, error => Assert.Equal(ResultErrorType.Validation, error.Type));

        var result = await host.Mediator.Send(
            new RegisterAccountCommand
            {
                Email = " new@example.com ",
                DisplayName = " New User ",
                Password = "Password1!",
                ConfirmPassword = "Password1!",
                PrivacyNoticeAccepted = true,
                PrivacyNoticeVersion = PrivacyNoticeCatalog.CurrentVersion
            },
            TestContext.Current.CancellationToken);
        Assert.True(result.IsSuccess);
        var account = Assert.Single(host.Accounts.Accounts);
        Assert.Equal(result.Value, account.UserId);
        Assert.Equal("new@example.com", account.Email);
        Assert.Equal("New User", account.DisplayName);
        Assert.Equal("Password1!", account.Password);
        Assert.False(account.EmailConfirmed);
        Assert.Equal(PermissionCatalog.ProspectRole, Assert.Single(account.Roles));
        var consent = Assert.Single(host.Accounts.Consents);
        Assert.Equal(ConsentTypeCatalog.PrivacyNotice, consent.TypeName);
        Assert.Equal(PrivacyNoticeCatalog.CurrentVersion, consent.Version);
        Assert.Equal("auth.register", Assert.Single(host.Audit.Entries).Action);

        var duplicate = await host.Mediator.Send(
            new RegisterAccountCommand
            {
                Email = "new@example.com",
                Password = "Password1!",
                ConfirmPassword = "Password1!",
                PrivacyNoticeAccepted = true,
                PrivacyNoticeVersion = PrivacyNoticeCatalog.CurrentVersion
            },
            TestContext.Current.CancellationToken);
        Assert.Equal(ResultErrorType.Conflict, Assert.Single(duplicate.Errors).Type);
    }

    [Fact]
    public async Task RegisterHandlesBlankDisplayNameCreationFailureAndMissingLookup()
    {
        using var host = new TestApplicationHost();
        host.Accounts.NextCreateResult = Result.ValidationFailure<Guid>(["Weak password."]);
        var failure = await host.Mediator.Send(
            new RegisterAccountCommand
            {
                Email = "new@example.com",
                Password = "Password1!",
                ConfirmPassword = "Password1!",
                PrivacyNoticeAccepted = true,
                PrivacyNoticeVersion = PrivacyNoticeCatalog.CurrentVersion
            },
            TestContext.Current.CancellationToken);
        Assert.Equal("Weak password.", Assert.Single(failure.Errors).Message);

        host.Accounts.NextCreateResult = null;
        host.AuthLookups.ConsentTypes.Clear();
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => host.Mediator.Send(
                new RegisterAccountCommand
                {
                    Email = "other@example.com",
                    DisplayName = " ",
                    Password = "Password1!",
                    ConfirmPassword = "Password1!",
                    PrivacyNoticeAccepted = true,
                    PrivacyNoticeVersion = PrivacyNoticeCatalog.CurrentVersion
                },
                TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task LoginValidatesAndHandlesPendingMissingWrongPasswordAndSuccess()
    {
        using var host = new TestApplicationHost();
        var missingFields = await host.Mediator.Send(
            new LoginCommand(),
            TestContext.Current.CancellationToken);
        Assert.Equal(2, missingFields.Errors.Count);

        var missing = await host.Mediator.Send(
            new LoginCommand { Email = "missing@example.com", Password = "Password1!" },
            TestContext.Current.CancellationToken);
        Assert.Equal(ResultErrorType.Unauthorized, Assert.Single(missing.Errors).Type);

        var account = host.Accounts.AddAccount("jane@example.com", "Password1!");
        var wrongPassword = await host.Mediator.Send(
            new LoginCommand { Email = "jane@example.com", Password = "wrong" },
            TestContext.Current.CancellationToken);
        Assert.Equal(ResultErrorType.Unauthorized, Assert.Single(wrongPassword.Errors).Type);

        host.Accounts.PendingSetups.Add(account.UserId);
        var pending = await host.Mediator.Send(
            new LoginCommand { Email = "jane@example.com", Password = "Password1!" },
            TestContext.Current.CancellationToken);
        Assert.Equal(ResultErrorType.Forbidden, Assert.Single(pending.Errors).Type);

        host.Accounts.PendingSetups.Remove(account.UserId);
        var success = await host.Mediator.Send(
            new LoginCommand { Email = " jane@example.com ", Password = "Password1!" },
            TestContext.Current.CancellationToken);
        Assert.True(success.IsSuccess);
        Assert.Equal(account.UserId, success.Value);
        Assert.Contains(host.Audit.Entries, entry => entry.Action == "auth.login" && entry.Outcome == AuditOutcomeCatalog.Success);
        Assert.Contains(host.Audit.Entries, entry => entry.Action == "auth.login" && entry.Outcome == AuditOutcomeCatalog.Failure);
    }

    [Fact]
    public async Task ExternalAuthenticationValidatesAndRegistersNewUser()
    {
        using var host = new TestApplicationHost();
        var invalid = await host.Mediator.Send(
            new CompleteExternalAuthenticationCommand(),
            TestContext.Current.CancellationToken);
        Assert.Contains("Identity provider is required.", invalid.Errors.Select(error => error.Message));
        Assert.Contains("External identity subject is required.", invalid.Errors.Select(error => error.Message));
        Assert.Contains("Email is required.", invalid.Errors.Select(error => error.Message));

        var wrongVersion = new CompleteExternalAuthenticationCommand
        {
            Provider = "google",
            Subject = "subject",
            Email = "external@example.com",
            PrivacyNoticeAccepted = true,
            PrivacyNoticeVersion = "old"
        }.Validate(TestApplicationHost.UtcNow.UtcDateTime);
        Assert.Contains(
            $"Privacy notice version must be '{PrivacyNoticeCatalog.CurrentVersion}'.",
            wrongVersion.Select(error => error.Message));

        var unsupported = await host.Mediator.Send(
            new CompleteExternalAuthenticationCommand
            {
                Provider = "Unknown",
                Subject = "subject",
                Email = "external@example.com",
                PrivacyNoticeAccepted = true,
                PrivacyNoticeVersion = PrivacyNoticeCatalog.CurrentVersion
            },
            TestContext.Current.CancellationToken);
        Assert.Equal("Unsupported identity provider.", Assert.Single(unsupported.Errors).Message);

        var noConsent = await host.Mediator.Send(
            new CompleteExternalAuthenticationCommand
            {
                Provider = "google",
                Subject = "subject",
                Email = "external@example.com"
            },
            TestContext.Current.CancellationToken);
        Assert.Equal(ResultErrorType.Validation, Assert.Single(noConsent.Errors).Type);

        var registered = await host.Mediator.Send(
            new CompleteExternalAuthenticationCommand
            {
                Provider = "google",
                Subject = " google-subject ",
                Email = " external@example.com ",
                DisplayName = " External User ",
                EmailVerified = true,
                PrivacyNoticeAccepted = true,
                PrivacyNoticeVersion = PrivacyNoticeCatalog.CurrentVersion
            },
            TestContext.Current.CancellationToken);
        Assert.True(registered.IsSuccess);
        Assert.True(registered.Value!.RequiresPasswordSetup);
        Assert.False(string.IsNullOrWhiteSpace(registered.Value.PasswordSetupToken));
        var account = Assert.Single(host.Accounts.Accounts);
        Assert.Equal(account.UserId, registered.Value.UserId);
        Assert.Equal("external@example.com", registered.Value.Email);
        Assert.Null(account.Password);
        Assert.True(account.EmailConfirmed);
        Assert.Equal(PermissionCatalog.ProspectRole, Assert.Single(account.Roles));
        Assert.Contains(account.UserId, host.Accounts.PendingSetups);
        Assert.Equal(IdentityProviderCatalog.Google, Assert.Single(host.Accounts.ExternalIdentities).ProviderName);
        Assert.Equal("google-subject", Assert.Single(host.Accounts.ExternalIdentities).Subject);
        Assert.Equal(ConsentTypeCatalog.PrivacyNotice, Assert.Single(host.Accounts.Consents).TypeName);

        var repeated = await host.Mediator.Send(
            new CompleteExternalAuthenticationCommand
            {
                Provider = "google",
                Subject = "google-subject",
                Email = "external@example.com"
            },
            TestContext.Current.CancellationToken);
        Assert.True(repeated.IsSuccess);
        Assert.True(repeated.Value!.RequiresPasswordSetup);
        Assert.NotEqual(registered.Value.PasswordSetupToken, repeated.Value.PasswordSetupToken);

        host.Accounts.NextCreateResult = Result.ValidationFailure<Guid>(["Creation failed."]);
        var failed = await host.Mediator.Send(
            new CompleteExternalAuthenticationCommand
            {
                Provider = "openid",
                Subject = "failed-subject",
                Email = "failed@example.com",
                PrivacyNoticeAccepted = true,
                PrivacyNoticeVersion = PrivacyNoticeCatalog.CurrentVersion
            },
            TestContext.Current.CancellationToken);
        Assert.Equal("Creation failed.", Assert.Single(failed.Errors).Message);
    }

    [Fact]
    public async Task ExternalAuthenticationLinksExistingAccountsAndEnforcesVerificationAndConsent()
    {
        using var host = new TestApplicationHost();
        var existing = host.Accounts.AddAccount("existing@example.com", "Password1!", "Existing");
        host.Accounts.PendingSetups.Remove(existing.UserId);

        var unverified = await host.Mediator.Send(
            new CompleteExternalAuthenticationCommand
            {
                Provider = "google",
                Subject = "unverified-subject",
                Email = "existing@example.com",
                EmailVerified = false,
                PrivacyNoticeAccepted = true,
                PrivacyNoticeVersion = PrivacyNoticeCatalog.CurrentVersion
            },
            TestContext.Current.CancellationToken);
        Assert.Equal(ResultErrorType.Conflict, Assert.Single(unverified.Errors).Type);

        var noConsent = await host.Mediator.Send(
            new CompleteExternalAuthenticationCommand
            {
                Provider = "google",
                Subject = "no-consent-subject",
                Email = "existing@example.com",
                EmailVerified = true
            },
            TestContext.Current.CancellationToken);
        Assert.Equal(ResultErrorType.Forbidden, Assert.Single(noConsent.Errors).Type);

        var linked = await host.Mediator.Send(
            new CompleteExternalAuthenticationCommand
            {
                Provider = "google",
                Subject = "verified-subject",
                Email = "existing@example.com",
                EmailVerified = true,
                PrivacyNoticeAccepted = true,
                PrivacyNoticeVersion = PrivacyNoticeCatalog.CurrentVersion
            },
            TestContext.Current.CancellationToken);
        Assert.True(linked.IsSuccess);
        Assert.False(linked.Value!.RequiresPasswordSetup);
        Assert.Null(linked.Value.PasswordSetupToken);
        Assert.Equal(existing.UserId, linked.Value.UserId);
        Assert.Single(host.Accounts.Consents);

        var linkedWithExistingConsent = await host.Mediator.Send(
            new CompleteExternalAuthenticationCommand
            {
                Provider = "openidconnect",
                Subject = "openid-subject",
                Email = "existing@example.com",
                EmailVerified = true
            },
            TestContext.Current.CancellationToken);
        Assert.True(linkedWithExistingConsent.IsSuccess);
        Assert.Equal(2, host.Accounts.ExternalIdentities.Count);

        var pendingAccount = host.Accounts.AddAccount("pending@example.com", password: null);
        host.Accounts.PendingSetups.Add(pendingAccount.UserId);
        var pendingLinked = await host.Mediator.Send(
            new CompleteExternalAuthenticationCommand
            {
                Provider = "google",
                Subject = "pending-subject",
                Email = "pending@example.com",
                EmailVerified = true,
                PrivacyNoticeAccepted = true,
                PrivacyNoticeVersion = PrivacyNoticeCatalog.CurrentVersion
            },
            TestContext.Current.CancellationToken);
        Assert.True(pendingLinked.IsSuccess);
        Assert.True(pendingLinked.Value!.RequiresPasswordSetup);
        Assert.NotNull(pendingLinked.Value.PasswordSetupToken);

        host.Accounts.ExternalIdentities.Add(new StoredExternalIdentity(
            Guid.NewGuid(),
            host.AuthLookups.Providers.Single(provider => provider.Name == IdentityProviderCatalog.Google).Id,
            IdentityProviderCatalog.Google,
            "orphan-subject"));
        var orphan = await host.Mediator.Send(
            new CompleteExternalAuthenticationCommand
            {
                Provider = "google",
                Subject = "orphan-subject",
                Email = "orphan@example.com"
            },
            TestContext.Current.CancellationToken);
        Assert.Equal(ResultErrorType.NotFound, Assert.Single(orphan.Errors).Type);
    }

    [Fact]
    public async Task ExternalAuthenticationThrowsWhenLookupsAreMissing()
    {
        using var host = new TestApplicationHost();
        host.AuthLookups.Providers.Clear();
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => host.Mediator.Send(
                new CompleteExternalAuthenticationCommand
                {
                    Provider = "google",
                    Subject = "subject",
                    Email = "external@example.com",
                    PrivacyNoticeAccepted = true,
                    PrivacyNoticeVersion = PrivacyNoticeCatalog.CurrentVersion
                },
                TestContext.Current.CancellationToken));

        using var host2 = new TestApplicationHost();
        host2.AuthLookups.ConsentTypes.Clear();
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => host2.Mediator.Send(
                new CompleteExternalAuthenticationCommand
                {
                    Provider = "google",
                    Subject = "subject",
                    Email = "external@example.com",
                    PrivacyNoticeAccepted = true,
                    PrivacyNoticeVersion = PrivacyNoticeCatalog.CurrentVersion
                },
                TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task PasswordSetupValidatesAndCompletesWithSingleUseToken()
    {
        using var host = new TestApplicationHost();
        var invalid = await host.Mediator.Send(
            new CompletePasswordSetupCommand(),
            TestContext.Current.CancellationToken);
        Assert.Contains("Email is required.", invalid.Errors.Select(error => error.Message));
        Assert.Contains("Password setup token is required.", invalid.Errors.Select(error => error.Message));
        Assert.Contains("Password is required.", invalid.Errors.Select(error => error.Message));

        var missing = await host.Mediator.Send(
            new CompletePasswordSetupCommand
            {
                Email = "missing@example.com",
                Token = "token",
                Password = "Password1!",
                ConfirmPassword = "Password1!"
            },
            TestContext.Current.CancellationToken);
        Assert.Equal(ResultErrorType.NotFound, Assert.Single(missing.Errors).Type);

        var account = host.Accounts.AddAccount("external@example.com", password: null);
        host.Accounts.PendingSetups.Add(account.UserId);
        host.Accounts.SetSetupToken(account.UserId, "valid-token");

        var invalidToken = await host.Mediator.Send(
            new CompletePasswordSetupCommand
            {
                Email = "external@example.com",
                Token = "bad-token",
                Password = "Password1!",
                ConfirmPassword = "Password1!"
            },
            TestContext.Current.CancellationToken);
        Assert.Equal("Invalid or expired password setup token.", Assert.Single(invalidToken.Errors).Message);

        var completed = await host.Mediator.Send(
            new CompletePasswordSetupCommand
            {
                Email = "external@example.com",
                Token = "valid-token",
                Password = "Password1!",
                ConfirmPassword = "Password1!"
            },
            TestContext.Current.CancellationToken);
        Assert.True(completed.IsSuccess);
        Assert.Equal(account.UserId, completed.Value);
        Assert.Equal("Password1!", account.Password);
        Assert.DoesNotContain(account.UserId, host.Accounts.PendingSetups);
        Assert.Equal("auth.password.setup", host.Audit.Entries[^1].Action);
        Assert.Contains(
            host.Audit.Entries,
            entry => entry.Action == "auth.password.setup" && entry.Outcome == AuditOutcomeCatalog.Success);

        var noLongerPending = await host.Mediator.Send(
            new CompletePasswordSetupCommand
            {
                Email = "external@example.com",
                Token = "valid-token",
                Password = "Password1!",
                ConfirmPassword = "Password1!"
            },
            TestContext.Current.CancellationToken);
        Assert.Equal(ResultErrorType.Conflict, Assert.Single(noLongerPending.Errors).Type);
    }

    [Fact]
    public async Task ExportAndDeleteAccountEnforcePermissionsAndCurrentUser()
    {
        using var host = new TestApplicationHost();
        var userId = host.Authorize(PermissionCatalog.AccountsRead, PermissionCatalog.AccountsExecute);
        var account = host.Accounts.AddAccount("jane@example.com", "Password1!", "Jane", userId: userId);
        account.Roles.Add(PermissionCatalog.EmployeeRole);
        host.Accounts.Consents.Add(new StoredConsent(
            userId,
            Guid.NewGuid(),
            ConsentTypeCatalog.PrivacyNotice,
            PrivacyNoticeCatalog.CurrentVersion,
            TestApplicationHost.UtcNow.UtcDateTime));
        host.Accounts.TimesheetExports.Add(new TimesheetExport(
            new DateTime(2026, 1, 5, 0, 0, 0, DateTimeKind.Utc),
            "Draft",
            8m,
            [new TimesheetEntryExport(new DateTime(2026, 1, 5, 0, 0, 0, DateTimeKind.Utc), 8m, "Development")]));

        var export = await host.Mediator.Send(
            new ExportMyDataQuery(),
            TestContext.Current.CancellationToken);
        Assert.True(export.IsSuccess);
        Assert.Equal("jane@example.com", export.Value!.Email);
        Assert.Equal("Jane", export.Value.DisplayName);
        Assert.Equal(PermissionCatalog.EmployeeRole, Assert.Single(export.Value.Roles));
        Assert.Equal(PrivacyNoticeCatalog.CurrentVersion, Assert.Single(export.Value.Consents).Version);
        Assert.Equal("Development", Assert.Single(Assert.Single(export.Value.Timesheets).Entries).Description);
        Assert.Equal("accounts.export", Assert.Single(host.Audit.Entries).Action);

        var delete = await host.Mediator.Send(
            new DeleteMyAccountCommand(),
            TestContext.Current.CancellationToken);
        Assert.True(delete.IsSuccess);
        Assert.Empty(host.Accounts.Accounts);
        Assert.Equal(userId, Assert.Single(host.Accounts.DeletedAccountIds));
        Assert.Contains(host.Audit.Entries, entry => entry.Action == "accounts.erase");

        host.CurrentUser.UserId = userId;
        host.CurrentUser.UserName = "jane@example.com";
        var missingExport = await host.Mediator.Send(
            new ExportMyDataQuery(),
            TestContext.Current.CancellationToken);
        Assert.Equal(ResultErrorType.NotFound, Assert.Single(missingExport.Errors).Type);

        var missingDelete = await host.Mediator.Send(
            new DeleteMyAccountCommand(),
            TestContext.Current.CancellationToken);
        Assert.Equal(ResultErrorType.NotFound, Assert.Single(missingDelete.Errors).Type);

        host.CurrentUser.UserId = null;
        host.Permissions.Revoke(userId, PermissionCatalog.AccountsRead);
        host.Permissions.Revoke(userId, PermissionCatalog.AccountsExecute);
        var forbiddenExport = await host.Mediator.Send(
            new ExportMyDataQuery(),
            TestContext.Current.CancellationToken);
        Assert.Equal(ResultErrorType.Unauthorized, Assert.Single(forbiddenExport.Errors).Type);

        var anonymousCurrentUser = new FakeCurrentUser();
        var exportHandler = new ExportMyDataHandler(anonymousCurrentUser, host.Accounts);
        var unauthorizedExport = await exportHandler.Handle(new ExportMyDataQuery(), CancellationToken.None);
        Assert.Equal(ResultErrorType.Unauthorized, Assert.Single(unauthorizedExport.Errors).Type);
        var deleteHandler = new DeleteMyAccountHandler(anonymousCurrentUser, host.Accounts);
        var unauthorizedDelete = await deleteHandler.Handle(new DeleteMyAccountCommand(), CancellationToken.None);
        Assert.Equal(ResultErrorType.Unauthorized, Assert.Single(unauthorizedDelete.Errors).Type);
    }

    [Fact]
    public void AuthCatalogsNormalizeProviders()
    {
        Assert.Equal(IdentityProviderCatalog.Google, IdentityProviderCatalog.Normalize(" google "));
        Assert.Equal(IdentityProviderCatalog.OpenIdConnect, IdentityProviderCatalog.Normalize("openid"));
        Assert.Equal(IdentityProviderCatalog.OpenIdConnect, IdentityProviderCatalog.Normalize("OpenIdConnect"));
        Assert.Null(IdentityProviderCatalog.Normalize(null));
        Assert.Null(IdentityProviderCatalog.Normalize("unknown"));
        Assert.Contains(PrivacyNoticeCatalog.Sections, section => section.Heading == "Security");
    }
}
