using HRManager.Application.Auth;
using HRManager.Application.Common;
using HRManager.Application.Security;
using HRManager.Domain.Interfaces;
using HRManager.Infrastructure.Context;
using HRManager.Infrastructure.Identity;
using HRManager.Infrastructure.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace HRManager.Infrastructure;

public enum DatabaseProvider
{
    Postgres,
    SqlServer
}

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var providerName = configuration["Database:Provider"] ?? DatabaseProvider.Postgres.ToString();
        if (!Enum.TryParse<DatabaseProvider>(providerName, ignoreCase: true, out var provider))
            throw new InvalidOperationException($"Unsupported database provider '{providerName}'.");

        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' is not configured.");

        services.AddLogging();
        services.AddHttpContextAccessor();

        services.AddDbContext<AppDbContext>(options =>
        {
            switch (provider)
            {
                case DatabaseProvider.Postgres:
                    options.UseNpgsql(connectionString, builder =>
                        builder.MigrationsAssembly("HRManager.Infrastructure.Postgres"));
                    break;
                case DatabaseProvider.SqlServer:
                    options.UseSqlServer(connectionString, builder =>
                        builder.MigrationsAssembly("HRManager.Infrastructure.SqlServer"));
                    break;
                default:
                    throw new InvalidOperationException($"Unsupported database provider '{providerName}'.");
            }
        });

        services.AddIdentity<ApplicationUser, ApplicationRole>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.SignIn.RequireConfirmedAccount = false;
            })
            .AddEntityFrameworkStores<AppDbContext>()
            .AddDefaultTokenProviders();

        services.AddScoped<ICurrentUser, HttpContextCurrentUser>();
        services.AddScoped<IPermissionService, PermissionService>();
        services.AddScoped<IAuditWriter, AuditWriter>();
        services.AddScoped<IUnitOfWork, EfUnitOfWork>();
        services.AddScoped<IEmployeeRepository, EmployeeRepository>();
        services.AddScoped<IPositionRepository, PositionRepository>();
        services.AddScoped<ITimesheetRepository, TimesheetRepository>();
        services.AddScoped<ITimesheetStatusRepository, TimesheetStatusRepository>();
        services.AddScoped<IAuthLookupRepository, AuthLookupRepository>();
        services.AddScoped<IAccountStore, AccountStore>();
        services.AddScoped<IPermissionGroupStore, PermissionGroupStore>();
        services.AddScoped<IJobRequestRepository, JobRequestRepository>();
        services.AddScoped<IPositionApplicationRepository, PositionApplicationRepository>();
        services.AddScoped<IRecruitmentLookupRepository, RecruitmentLookupRepository>();

        return services;
    }

    public static IServiceCollection AddPermissionAuthorization(this IServiceCollection services)
    {
        services.AddScoped<IAuthorizationHandler, PermissionAuthorizationHandler>();
        services.AddScoped<IAuthorizationHandler, AdminGroupAuthorizationHandler>();
        services.AddAuthorization(options =>
        {
            options.AddPolicy(
                PermissionCatalog.AdminGroupPolicy,
                policy => policy.Requirements.Add(new AdminGroupRequirement()));

            foreach (var permission in PermissionCatalog.All)
            {
                options.AddPolicy(
                    permission.Key,
                    policy => policy.Requirements.Add(new PermissionRequirement(permission.Key)));
            }
        });

        return services;
    }
}
