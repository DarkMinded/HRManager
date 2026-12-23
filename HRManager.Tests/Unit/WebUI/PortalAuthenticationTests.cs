using HRManager.Infrastructure.Identity;
using HRManager.Tests.Support;
using HRManager.WebUI.Identity;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace HRManager.Tests.Unit.WebUI;

[Trait("Category", "Unit")]
public class PortalAuthenticationTests
{
    [Fact]
    public async Task SignInUsesLoginCommandAndSignsInResolvedUser()
    {
        using var host = new TestApplicationHost();
        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            Email = "jane@example.com",
            UserName = "jane@example.com"
        };
        host.Accounts.AddAccount("jane@example.com", "Password1!", userId: user.Id);
        var userManager = new FakeUserManager(user);
        var signInManager = new FakeSignInManager(userManager);
        var authentication = new PortalAuthentication(host.Mediator, userManager, signInManager);

        var success = await authentication.SignInAsync("jane@example.com", "Password1!");
        Assert.True(success.IsSuccess);
        Assert.Same(user, signInManager.SignedInUser);
        Assert.Equal("auth.login", Assert.Single(host.Audit.Entries).Action);

        var wrongPassword = await authentication.SignInAsync("jane@example.com", "wrong");
        Assert.False(wrongPassword.IsSuccess);
        Assert.Equal("Invalid email or password.", Assert.Single(wrongPassword.Errors).Message);

        var missing = await authentication.SignInAsync("missing@example.com", "Password1!");
        Assert.False(missing.IsSuccess);

        host.Accounts.AddAccount("pending@example.com", null, userId: Guid.NewGuid());
        var pendingId = host.Accounts.Accounts.Single(account => account.Email == "pending@example.com").UserId;
        host.Accounts.PendingSetups.Add(pendingId);
        var pending = await authentication.SignInAsync("pending@example.com", "Password1!");
        Assert.False(pending.IsSuccess);
        Assert.Equal("Password setup is required before signing in.", Assert.Single(pending.Errors).Message);

        var signInById = await authentication.SignInByUserIdAsync(user.Id);
        Assert.True(signInById);
        Assert.False(await authentication.SignInByUserIdAsync(Guid.NewGuid()));

        var missingUserHost = new TestApplicationHost();
        var missingUserManager = new FakeUserManager(user);
        var missingUserSignIn = new FakeSignInManager(missingUserManager);
        var missingUserAuthentication = new PortalAuthentication(
            missingUserHost.Mediator,
            missingUserManager,
            missingUserSignIn);
        var account = missingUserHost.Accounts.AddAccount("ghost@example.com", "Password1!");
        missingUserHost.Accounts.Accounts.Remove(account);
        missingUserHost.Accounts.AddAccount("ghost@example.com", "Password1!");
        var ghost = await missingUserAuthentication.SignInAsync("ghost@example.com", "Password1!");
        Assert.False(ghost.IsSuccess);
        Assert.Equal("Invalid email or password.", Assert.Single(ghost.Errors).Message);

        await authentication.SignOutAsync();
        Assert.True(signInManager.SignOutCalled);
    }

    private sealed class FakeUserManager : UserManager<ApplicationUser>
    {
        private readonly ApplicationUser _user;

        public FakeUserManager(ApplicationUser user)
            : base(
                new FakeUserStore(),
                Microsoft.Extensions.Options.Options.Create(new IdentityOptions()),
                new PasswordHasher<ApplicationUser>(),
                [],
                [],
                new UpperInvariantLookupNormalizer(),
                new IdentityErrorDescriber(),
                new ServiceCollection().BuildServiceProvider(),
                NullLogger<UserManager<ApplicationUser>>.Instance)
        {
            _user = user;
        }

        public Dictionary<string, ApplicationUser> UsersByEmail { get; } = new(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, ApplicationUser> UsersByName { get; } = new(StringComparer.OrdinalIgnoreCase);
        public string? LastNameLookup { get; private set; }

        public override Task<ApplicationUser?> FindByEmailAsync(string email) =>
            Task.FromResult(UsersByEmail.GetValueOrDefault(email));

        public override Task<ApplicationUser?> FindByNameAsync(string userName)
        {
            LastNameLookup = userName;
            return Task.FromResult(UsersByName.GetValueOrDefault(userName));
        }

        public override Task<ApplicationUser?> FindByIdAsync(string userId) =>
            Task.FromResult(userId == _user.Id.ToString() ? _user : null);
    }

    private sealed class FakeSignInManager : SignInManager<ApplicationUser>
    {
        public FakeSignInManager(UserManager<ApplicationUser> userManager)
            : base(
                userManager,
                new HttpContextAccessor(),
                new FakeClaimsPrincipalFactory(),
                Microsoft.Extensions.Options.Options.Create(new IdentityOptions()),
                NullLogger<SignInManager<ApplicationUser>>.Instance,
                new FakeAuthenticationSchemeProvider(),
                new FakeUserConfirmation())
        {
        }

        public ApplicationUser? SignedInUser { get; private set; }
        public bool SignOutCalled { get; private set; }

        public override Task SignInAsync(
            ApplicationUser user,
            bool isPersistent,
            string? authenticationMethod = null)
        {
            SignedInUser = user;
            return Task.CompletedTask;
        }

        public override Task SignOutAsync()
        {
            SignOutCalled = true;
            return Task.CompletedTask;
        }
    }

    private sealed class FakeUserStore : IUserStore<ApplicationUser>
    {
        public void Dispose()
        {
        }

        public Task<string> GetUserIdAsync(ApplicationUser user, CancellationToken cancellationToken) =>
            Task.FromResult(user.Id.ToString());

        public Task<string?> GetUserNameAsync(ApplicationUser user, CancellationToken cancellationToken) =>
            Task.FromResult(user.UserName);

        public Task SetUserNameAsync(ApplicationUser user, string? userName, CancellationToken cancellationToken) =>
            Task.CompletedTask;

        public Task<string?> GetNormalizedUserNameAsync(ApplicationUser user, CancellationToken cancellationToken) =>
            Task.FromResult(user.NormalizedUserName);

        public Task SetNormalizedUserNameAsync(ApplicationUser user, string? normalizedName, CancellationToken cancellationToken) =>
            Task.CompletedTask;

        public Task<IdentityResult> CreateAsync(ApplicationUser user, CancellationToken cancellationToken) =>
            Task.FromResult(IdentityResult.Success);

        public Task<IdentityResult> UpdateAsync(ApplicationUser user, CancellationToken cancellationToken) =>
            Task.FromResult(IdentityResult.Success);

        public Task<IdentityResult> DeleteAsync(ApplicationUser user, CancellationToken cancellationToken) =>
            Task.FromResult(IdentityResult.Success);

        public Task<ApplicationUser?> FindByIdAsync(string userId, CancellationToken cancellationToken) =>
            Task.FromResult<ApplicationUser?>(null);

        public Task<ApplicationUser?> FindByNameAsync(string normalizedUserName, CancellationToken cancellationToken) =>
            Task.FromResult<ApplicationUser?>(null);
    }

    private sealed class FakeClaimsPrincipalFactory : IUserClaimsPrincipalFactory<ApplicationUser>
    {
        public Task<System.Security.Claims.ClaimsPrincipal> CreateAsync(ApplicationUser user) =>
            Task.FromResult(new System.Security.Claims.ClaimsPrincipal());
    }

    private sealed class FakeAuthenticationSchemeProvider : IAuthenticationSchemeProvider
    {
        public Task<AuthenticationScheme?> GetSchemeAsync(string name) => Task.FromResult<AuthenticationScheme?>(null);
        public void AddScheme(AuthenticationScheme scheme)
        {
        }

        public Task<IEnumerable<AuthenticationScheme>> GetAllSchemesAsync() =>
            Task.FromResult<IEnumerable<AuthenticationScheme>>([]);

        public Task<IEnumerable<AuthenticationScheme>> GetRequestHandlerSchemesAsync() =>
            Task.FromResult<IEnumerable<AuthenticationScheme>>([]);

        public void RemoveScheme(string name)
        {
        }

        public Task<AuthenticationScheme?> GetDefaultAuthenticateSchemeAsync() => Task.FromResult<AuthenticationScheme?>(null);
        public Task<AuthenticationScheme?> GetDefaultChallengeSchemeAsync() => Task.FromResult<AuthenticationScheme?>(null);
        public Task<AuthenticationScheme?> GetDefaultForbidSchemeAsync() => Task.FromResult<AuthenticationScheme?>(null);
        public Task<AuthenticationScheme?> GetDefaultSignInSchemeAsync() => Task.FromResult<AuthenticationScheme?>(null);
        public Task<AuthenticationScheme?> GetDefaultSignOutSchemeAsync() => Task.FromResult<AuthenticationScheme?>(null);
    }

    private sealed class FakeUserConfirmation : IUserConfirmation<ApplicationUser>
    {
        public Task<bool> IsConfirmedAsync(UserManager<ApplicationUser> manager, ApplicationUser user) =>
            Task.FromResult(true);
    }
}
