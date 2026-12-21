using HRManager.Application.Common;
using HRManager.Application.Security;
using HRManager.Domain.Entities;
using HRManager.Domain.Interfaces;
using HRManager.Infrastructure;
using HRManager.Infrastructure.Context;
using HRManager.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.MsSql;
using Testcontainers.PostgreSql;

namespace HRManager.Tests.Integration.Infrastructure;

[Trait("Category", "Integration")]
public sealed class IdentityInfrastructureTests
{
    [Fact]
    public async Task IdentityPermissionsAuditAndRepositoriesPersistInPostgreSql()
    {
        var container = new PostgreSqlBuilder("postgres:17-alpine")
            .WithDatabase("hrmanager_tests")
            .Build();

        var cancellationToken = TestContext.Current.CancellationToken;
        await container.StartAsync(cancellationToken);
        try
        {
            await VerifyAsync("Postgres", container.GetConnectionString(), cancellationToken);
        }
        finally
        {
            await container.DisposeAsync();
        }
    }

    [Fact]
    public async Task IdentityPermissionsAuditAndRepositoriesPersistInSqlServer()
    {
        var container = new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest")
            .WithDatabase("hrmanager_tests")
            .Build();

        var cancellationToken = TestContext.Current.CancellationToken;
        await container.StartAsync(cancellationToken);
        try
        {
            await VerifyAsync("SqlServer", container.GetConnectionString(), cancellationToken);
        }
        finally
        {
            await container.DisposeAsync();
        }
    }

    private static async Task VerifyAsync(string provider, string connectionString, CancellationToken cancellationToken)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Database:Provider"] = provider,
                ["ConnectionStrings:DefaultConnection"] = connectionString
            })
            .Build();

        var services = new ServiceCollection();
        services.AddInfrastructure(configuration);
        await using var serviceProvider = services.BuildServiceProvider();

        using (var scope = serviceProvider.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await context.Database.MigrateAsync(cancellationToken);
        }

        var seedOptions = new SeedOptions("admin@example.com", "Admin123!", "Administrator");
        await IdentitySeeder.SeedAsync(serviceProvider, seedOptions, cancellationToken);
        await IdentitySeeder.SeedAsync(serviceProvider, seedOptions, cancellationToken);

        using (var scope = serviceProvider.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

            Assert.Equal(PermissionCatalog.All.Count, await context.Permissions.CountAsync(cancellationToken));
            Assert.Equal(
                PermissionCatalog.Roles.Count,
                await context.RolePermissions.Select(rolePermission => rolePermission.RoleId).Distinct().CountAsync(cancellationToken));

            var admin = await userManager.FindByEmailAsync("admin@example.com");
            Assert.NotNull(admin);
            Assert.Equal("Administrator", admin.DisplayName);
            Assert.True(await userManager.IsInRoleAsync(admin, PermissionCatalog.AdminRole));

            var permissionService = scope.ServiceProvider.GetRequiredService<IPermissionService>();
            Assert.True(await permissionService.HasPermissionAsync(admin.Id, PermissionCatalog.PositionsWrite, cancellationToken));
            Assert.False(await permissionService.HasPermissionAsync(admin.Id, "unknown.permission", cancellationToken));

            var employeeUser = new ApplicationUser
            {
                UserName = "employee@example.com",
                Email = "employee@example.com",
                EmailConfirmed = true
            };
            Assert.True((await userManager.CreateAsync(employeeUser, "Employee123!")).Succeeded);
            Assert.True((await userManager.AddToRoleAsync(employeeUser, PermissionCatalog.EmployeeRole)).Succeeded);
            Assert.True(await permissionService.HasPermissionAsync(employeeUser.Id, PermissionCatalog.PositionsRead, cancellationToken));
            Assert.False(await permissionService.HasPermissionAsync(employeeUser.Id, PermissionCatalog.PositionsWrite, cancellationToken));

            var auditWriter = scope.ServiceProvider.GetRequiredService<IAuditWriter>();
            var occurredAtUtc = new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc);
            await auditWriter.WriteAsync(
                new AuditLogEntry(
                    "positions.create",
                    "Position",
                    "target",
                    AuditOutcome.Success,
                    "Created",
                    admin.Id,
                    admin.UserName,
                    occurredAtUtc),
                cancellationToken);
            var auditLog = await context.AuditLogs.SingleAsync(log => log.Action == "positions.create", cancellationToken);
            Assert.Equal("Position", auditLog.EntityType);
            Assert.Equal("target", auditLog.Target);
            Assert.Equal(occurredAtUtc, auditLog.CreatedAtUtc);
            Assert.Equal(admin.Id, auditLog.CreatedById);

            var positionRepository = scope.ServiceProvider.GetRequiredService<IPositionRepository>();
            var position = new Position("Developer", "Builds software", 1);
            await positionRepository.AddAsync(position, cancellationToken);
            await positionRepository.RemoveAsync(position.Id, cancellationToken);
            Assert.Null(await positionRepository.GetByIdAsync(position.Id, cancellationToken));
            Assert.Empty(await positionRepository.GetAllAsync(cancellationToken));

            var employeeRepository = scope.ServiceProvider.GetRequiredService<IEmployeeRepository>();
            var employee = new Employee("Jane Doe", new DateTime(1990, 5, 20), new DateTime(2024, 1, 1));
            await employeeRepository.AddAsync(employee, cancellationToken);
            var storedEmployee = await employeeRepository.GetByIdAsync(employee.Id, cancellationToken);
            Assert.NotNull(storedEmployee);
            Assert.Equal("Jane Doe", storedEmployee.Name);

            storedEmployee.ChangeName("Jane Smith");
            await employeeRepository.UpdateAsync(storedEmployee, cancellationToken);
            Assert.Equal("Jane Smith", (await employeeRepository.GetByIdAsync(employee.Id, cancellationToken))!.Name);
            Assert.Single(await employeeRepository.GetAllAsync(cancellationToken));

            await employeeRepository.RemoveAsync(employee.Id, cancellationToken);
            Assert.Null(await employeeRepository.GetByIdAsync(employee.Id, cancellationToken));

            var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                unitOfWork.ExecuteInTransactionAsync<bool>(async token =>
                {
                    await positionRepository.AddAsync(
                        new Position("Rolled Back", "Must not persist", 1),
                        token);
                    throw new InvalidOperationException("Rollback.");
                }, cancellationToken));
            Assert.DoesNotContain(
                await positionRepository.GetAllAsync(cancellationToken),
                position => position.Name == "Rolled Back");

            var committedId = await unitOfWork.ExecuteInTransactionAsync(
                async token =>
                {
                    var committed = new Position("Committed", "Must persist", 1);
                    await positionRepository.AddAsync(committed, token);
                    return committed.Id;
                },
                cancellationToken);
            Assert.NotNull(await positionRepository.GetByIdAsync(committedId, cancellationToken));

            var nestedId = await unitOfWork.ExecuteInTransactionAsync(
                async outerToken => await unitOfWork.ExecuteInTransactionAsync(
                    async innerToken =>
                    {
                        var nested = new Position("Nested", "Reuses transaction", 1);
                        await positionRepository.AddAsync(nested, innerToken);
                        return nested.Id;
                    },
                    outerToken),
                cancellationToken);
            Assert.NotNull(await positionRepository.GetByIdAsync(nestedId, cancellationToken));
        }
    }
}
