using HRManager.Application;
using HRManager.Application.Common;
using HRManager.Infrastructure;
using HRManager.Infrastructure.Context;
using HRManager.Infrastructure.Identity;
using HRManager.WebUI.Components;
using HRManager.WebUI.Identity;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

var externalAuthentication = builder.Services.AddAuthentication();
var googleSection = builder.Configuration.GetSection("Authentication:Google");
if (!string.IsNullOrWhiteSpace(googleSection["ClientId"])
    && !string.IsNullOrWhiteSpace(googleSection["ClientSecret"]))
{
    externalAuthentication.AddGoogle(options =>
    {
        options.ClientId = googleSection["ClientId"]!;
        options.ClientSecret = googleSection["ClientSecret"]!;
        options.SignInScheme = IdentityConstants.ExternalScheme;
        options.UsePkce = true;
    });
}

var openIdSection = builder.Configuration.GetSection("Authentication:OpenIdConnect");
if (!string.IsNullOrWhiteSpace(openIdSection["Authority"])
    && !string.IsNullOrWhiteSpace(openIdSection["ClientId"])
    && !string.IsNullOrWhiteSpace(openIdSection["ClientSecret"]))
{
    externalAuthentication.AddOpenIdConnect(options =>
    {
        options.Authority = openIdSection["Authority"];
        options.ClientId = openIdSection["ClientId"]!;
        options.ClientSecret = openIdSection["ClientSecret"]!;
        options.ResponseType = "code";
        options.UsePkce = true;
        options.SignInScheme = IdentityConstants.ExternalScheme;
        options.SaveTokens = false;
        options.GetClaimsFromUserInfoEndpoint = true;
        options.Scope.Add("email");
    });
}

builder.Services.AddPermissionAuthorization();
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/login";
    options.AccessDeniedPath = "/access-denied";
    options.Events.OnRedirectToLogin = context =>
    {
        var returnUrl = context.Request.PathBase + context.Request.Path + context.Request.QueryString;
        context.Response.Redirect($"/login?returnUrl={Uri.EscapeDataString(returnUrl)}");
        return Task.CompletedTask;
    };
    options.Events.OnRedirectToAccessDenied = context =>
    {
        context.Response.Redirect("/access-denied");
        return Task.CompletedTask;
    };
});
builder.Services.AddScoped<ICurrentUser, BlazorCurrentUser>();
builder.Services.AddScoped<IPortalAuthentication, PortalAuthentication>();
builder.Services.AddSingleton<TestAccountDirectory>();
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

var app = builder.Build();

if (app.Configuration.GetValue<bool>("ApplyMigrationsOnStartup"))
{
    await using var scope = app.Services.CreateAsyncScope();
    await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();
    await IdentitySeeder.SeedAsync(app.Services, app.Configuration);
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

app.MapStaticAssets();
app.MapExternalAuthenticationEndpoints();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

await app.RunAsync();

public partial class Program;
