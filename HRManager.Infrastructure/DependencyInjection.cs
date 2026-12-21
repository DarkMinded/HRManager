using HRManager.Infrastructure.Context;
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

        return services;
    }
}
