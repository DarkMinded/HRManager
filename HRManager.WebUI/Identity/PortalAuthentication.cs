using HRManager.Application.Auth;
using HRManager.Application.Common;
using HRManager.Infrastructure.Identity;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace HRManager.WebUI.Identity;

public interface IPortalAuthentication
{
    Task<Result> SignInAsync(string email, string password);
    Task<bool> SignInByUserIdAsync(Guid userId);
    Task SignOutAsync();
}

public sealed class PortalAuthentication : IPortalAuthentication
{
    private readonly IMediator _mediator;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;

    public PortalAuthentication(
        IMediator mediator,
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager)
    {
        _mediator = mediator;
        _userManager = userManager;
        _signInManager = signInManager;
    }

    public async Task<Result> SignInAsync(string email, string password)
    {
        var result = await _mediator.Send(new LoginCommand
        {
            Email = email,
            Password = password
        });
        if (!result.IsSuccess)
            return result;

        var user = await _userManager.FindByIdAsync(result.Value.ToString());
        if (user is null)
            return Result.Unauthorized("Invalid email or password.");

        await _signInManager.SignInAsync(user, isPersistent: false);
        return Result.Success();
    }

    public async Task<bool> SignInByUserIdAsync(Guid userId)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user is null)
            return false;

        await _signInManager.SignInAsync(user, isPersistent: false);
        return true;
    }

    public Task SignOutAsync() => _signInManager.SignOutAsync();
}
