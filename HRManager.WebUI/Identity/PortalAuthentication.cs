using HRManager.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;

namespace HRManager.WebUI.Identity;

public interface IPortalAuthentication
{
    Task<bool> SignInAsync(string email, string password);
    Task SignOutAsync();
}

public sealed class PortalAuthentication : IPortalAuthentication
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;

    public PortalAuthentication(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager)
    {
        _userManager = userManager;
        _signInManager = signInManager;
    }

    public async Task<bool> SignInAsync(string email, string password)
    {
        var user = await _userManager.FindByEmailAsync(email)
            ?? await _userManager.FindByNameAsync(email);
        if (user is null)
            return false;

        var result = await _signInManager.PasswordSignInAsync(
            user,
            password,
            isPersistent: false,
            lockoutOnFailure: false);
        return result.Succeeded;
    }

    public Task SignOutAsync() => _signInManager.SignOutAsync();
}
