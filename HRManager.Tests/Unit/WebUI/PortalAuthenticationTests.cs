using HRManager.Infrastructure.Identity;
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
    public async Task SignInFindsUserByEmailOrNameAndReturnsSignInResult()
    {
        var user = new ApplicationUser { Email = "jane@example.com", UserName = "jane@example.com" };
        var userManager = new FakeUserManager(user);
        var signInManager = new FakeSignInManager(userManager);
        var authentication = new PortalAuthentication(userManager, signInManager);

        Assert.True(await authentication.SignInAsync("jane@example.com", "Password1!"));
        Assert.Same(user, signInManager.LastUser);

        userManager.UsersByEmail.Clear();
        userManager.UsersByName["jane"] = user;
        Assert.True(await authentication.SignInAsync("jane", "Password1!"));
        Assert.Equal("jane", userManager.LastNameLookup);

        userManager.UsersByName.Clear();
        Assert.False(await authentication.SignInAsync("missing@example.com", "Password1!"));
        Assert.Equal(2, signInManager.SignInCalls);

        userManager.UsersByEmail["jane@example.com"] = user;
        signInManager.Result = SignInResult.Failed;
        Assert.False(await authentication.SignInAsync("jane@example.com", "wrong"));
        Assert.Equal(3, signInManager.SignInCalls);

        await authentication.SignOutAsync();
        Assert.True(signInManager.SignOutCalled);
    }

    private sealed class FakeUserManager : UserManager<ApplicationUser>
    {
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
            if (user.Email is not null)
                UsersByEmail[user.Email] = user;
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

        public SignInResult Result { get; set; } = SignInResult.Success;
        public ApplicationUser? LastUser { get; private set; }
        public int SignInCalls { get; private set; }
        public bool SignOutCalled { get; private set; }

        public override Task<SignInResult> PasswordSignInAsync(
            ApplicationUser user,
            string password,
            bool isPersistent,
            bool lockoutOnFailure)
        {
            LastUser = user;
            SignInCalls++;
            return Task.FromResult(Result);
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
