using HRManager.Application.Auth;
using HRManager.Application.Common;
using HRManager.Application.Security;
using HRManager.Domain.Entities;
using HRManager.Infrastructure.Context;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace HRManager.Infrastructure.Identity;

public sealed record SeedOptions(
    string? AdminEmail = null,
    string? AdminPassword = null,
    string? AdminDisplayName = null,
    bool IncludeTestUsers = false)
{
    public const string DefaultAdminEmail = "admin@hrmanager.local";
    public const string DefaultAdminPassword = "Admin123!";
    public const string DefaultAdminDisplayName = "Administrator";

    public static SeedOptions FromConfiguration(IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        return new SeedOptions(
            Resolve(configuration["Seed:AdminEmail"], DefaultAdminEmail),
            Resolve(configuration["Seed:AdminPassword"], DefaultAdminPassword),
            Resolve(configuration["Seed:AdminDisplayName"], DefaultAdminDisplayName),
            configuration.GetValue<bool>("Seed:TestUsers"));
    }

    private static string Resolve(string? value, string fallback) =>
        string.IsNullOrWhiteSpace(value) ? fallback : value.Trim();
}

public static class IdentitySeeder
{
    public static async Task SeedAsync(
        IServiceProvider services,
        SeedOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<ApplicationRole>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var roles = new Dictionary<string, ApplicationRole>(StringComparer.OrdinalIgnoreCase);
        foreach (var roleName in PermissionCatalog.Roles)
        {
            var role = await roleManager.FindByNameAsync(roleName);
            if (role is null)
            {
                role = new ApplicationRole(roleName);
                var roleResult = await roleManager.CreateAsync(role);
                EnsureSucceeded(roleResult, $"create role '{roleName}'");
            }

            roles[roleName] = role;
        }

        var actionsByName = await EnsureLookupsAsync(
            context.PermissionActions,
            PermissionCatalog.All.Select(definition => definition.Action),
            name => new PermissionAction(name),
            action => action.Name,
            cancellationToken);

        var existingPermissions = await context.Permissions.ToListAsync(cancellationToken);
        var permissionsByKey = existingPermissions.ToDictionary(permission => permission.Key, StringComparer.Ordinal);
        foreach (var definition in PermissionCatalog.All)
        {
            if (permissionsByKey.ContainsKey(definition.Key))
                continue;

            var permission = new Permission(
                definition.Resource,
                actionsByName[definition.Action],
                definition.Description);
            await context.Permissions.AddAsync(permission, cancellationToken);
            permissionsByKey[permission.Key] = permission;
        }

        await EnsureLookupsAsync(
            context.AuditOutcomes,
            AuditOutcomeCatalog.All,
            name => new AuditOutcome(name),
            outcome => outcome.Name,
            cancellationToken);

        await EnsureLookupsAsync(
            context.TimesheetStatuses,
            TimesheetStatusCatalog.All,
            name => new TimesheetStatus(name),
            status => status.Name,
            cancellationToken);

        await EnsureLookupsAsync(
            context.JobRequestStatuses,
            JobRequestStatusCatalog.All,
            name => new JobRequestStatus(name),
            status => status.Name,
            cancellationToken);

        await EnsureLookupsAsync(
            context.PositionApplicationStatuses,
            ApplicationStatusCatalog.All,
            name => new PositionApplicationStatus(name),
            status => status.Name,
            cancellationToken);

        await EnsureLookupsAsync(
            context.IdentityProviders,
            IdentityProviderCatalog.All,
            name => new IdentityProvider(name),
            provider => provider.Name,
            cancellationToken);

        await EnsureLookupsAsync(
            context.ConsentTypes,
            ConsentTypeCatalog.All,
            name => new ConsentType(name),
            consentType => consentType.Name,
            cancellationToken);

        await context.SaveChangesAsync(cancellationToken);

        var existingRolePermissions = await context.RolePermissions
            .IgnoreQueryFilters()
            .Select(rolePermission => new { rolePermission.RoleId, rolePermission.PermissionId })
            .ToListAsync(cancellationToken);
        var existingPairs = existingRolePermissions
            .Select(pair => (pair.RoleId, pair.PermissionId))
            .ToHashSet();

        foreach (var roleName in PermissionCatalog.Roles)
        {
            var role = roles[roleName];
            foreach (var permissionKey in PermissionCatalog.DefaultPermissionsFor(roleName))
            {
                var permission = permissionsByKey[permissionKey];
                if (existingPairs.Contains((role.Id, permission.Id)))
                    continue;

                await context.RolePermissions.AddAsync(
                    new RolePermission(role.Id, permission.Id),
                    cancellationToken);
                existingPairs.Add((role.Id, permission.Id));
            }
        }

        await context.SaveChangesAsync(cancellationToken);

        if (options is not null && !string.IsNullOrWhiteSpace(options.AdminEmail))
        {
            var adminEmail = options.AdminEmail.Trim();
            var user = await userManager.FindByEmailAsync(adminEmail);
            if (user is null)
            {
                if (string.IsNullOrWhiteSpace(options.AdminPassword))
                    throw new InvalidOperationException("Seed admin password is required to create the admin user.");

                user = new ApplicationUser
                {
                    UserName = adminEmail,
                    Email = adminEmail,
                    EmailConfirmed = true,
                    DisplayName = options.AdminDisplayName ?? "Administrator"
                };

                var createResult = await userManager.CreateAsync(user, options.AdminPassword);
                EnsureSucceeded(createResult, "create seed admin user");
            }

            if (!await userManager.IsInRoleAsync(user, PermissionCatalog.AdminRole))
            {
                var roleResult = await userManager.AddToRoleAsync(user, PermissionCatalog.AdminRole);
                EnsureSucceeded(roleResult, "assign admin role to seed admin user");
            }
        }

        if (options is not null && options.IncludeTestUsers)
            await SeedTestUsersAsync(userManager);
    }

    private static async Task SeedTestUsersAsync(UserManager<ApplicationUser> userManager)
    {
        foreach (var account in TestUserCatalog.Accounts)
        {
            var user = await userManager.FindByEmailAsync(account.Email);
            if (user is null)
            {
                user = new ApplicationUser
                {
                    UserName = account.Email,
                    Email = account.Email,
                    EmailConfirmed = true,
                    DisplayName = account.DisplayName
                };

                var createResult = await userManager.CreateAsync(user, account.Password);
                EnsureSucceeded(createResult, $"create test user '{account.Email}'");
            }

            if (!await userManager.IsInRoleAsync(user, account.Role))
            {
                var roleResult = await userManager.AddToRoleAsync(user, account.Role);
                EnsureSucceeded(roleResult, $"assign role '{account.Role}' to test user '{account.Email}'");
            }
        }
    }

    public static Task SeedAsync(
        IServiceProvider services,
        IConfiguration configuration,
        CancellationToken cancellationToken = default)
    {
        return SeedAsync(services, SeedOptions.FromConfiguration(configuration), cancellationToken);
    }

    private static async Task<Dictionary<string, TEntity>> EnsureLookupsAsync<TEntity>(
        DbSet<TEntity> lookupSet,
        IEnumerable<string> names,
        Func<string, TEntity> create,
        Func<TEntity, string> nameSelector,
        CancellationToken cancellationToken)
        where TEntity : Entity
    {
        var existing = await lookupSet.ToListAsync(cancellationToken);
        var byName = existing.ToDictionary(nameSelector, StringComparer.Ordinal);
        foreach (var name in names.Distinct(StringComparer.Ordinal))
        {
            if (byName.ContainsKey(name))
                continue;

            var entity = create(name);
            await lookupSet.AddAsync(entity, cancellationToken);
            byName[name] = entity;
        }

        return byName;
    }

    private static void EnsureSucceeded(IdentityResult result, string operation)
    {
        if (result.Succeeded)
            return;

        var errors = string.Join("; ", result.Errors.Select(error => error.Description));
        throw new InvalidOperationException($"Failed to {operation}: {errors}");
    }
}
