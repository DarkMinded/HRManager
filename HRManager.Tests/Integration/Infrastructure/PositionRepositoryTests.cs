using HRManager.Domain.Entities;
using HRManager.Infrastructure.Context;
using HRManager.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Testcontainers.MsSql;
using Testcontainers.PostgreSql;

namespace HRManager.Tests.Integration.Infrastructure;

[Trait("Category", "Integration")]
public sealed class PositionRepositoryTests
{
    [Fact]
    public async Task PositionRepositoryPersistsAndUpdatesPositionInPostgreSql()
    {
        var container = new PostgreSqlBuilder("postgres:17-alpine")
            .WithDatabase("hrmanager_tests")
            .Build();

        var cancellationToken = TestContext.Current.CancellationToken;
        await container.StartAsync(cancellationToken);
        try
        {
            await VerifyPositionRepositoryAsync(
                options => options.UseNpgsql(
                    container.GetConnectionString(),
                    builder => builder.MigrationsAssembly("HRManager.Infrastructure.Postgres")),
                cancellationToken);
        }
        finally
        {
            await container.DisposeAsync();
        }
    }

    [Fact]
    public async Task PositionRepositoryPersistsAndUpdatesPositionInSqlServer()
    {
        var container = new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest")
            .WithDatabase("hrmanager_tests")
            .Build();

        var cancellationToken = TestContext.Current.CancellationToken;
        await container.StartAsync(cancellationToken);
        try
        {
            await VerifyPositionRepositoryAsync(
                options => options.UseSqlServer(
                    container.GetConnectionString(),
                    builder => builder.MigrationsAssembly("HRManager.Infrastructure.SqlServer")),
                cancellationToken);
        }
        finally
        {
            await container.DisposeAsync();
        }
    }

    private static async Task VerifyPositionRepositoryAsync(
        Action<DbContextOptionsBuilder> configureProvider,
        CancellationToken cancellationToken)
    {
        var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>();
        configureProvider(optionsBuilder);
        var options = optionsBuilder.Options;

        Guid positionId;
        await using (var context = new AppDbContext(options))
        {
            await context.Database.MigrateAsync(cancellationToken);
            var repository = new PositionRepository(context);
            await repository.AddAsync(new Position("Developer", "Builds software", 2), cancellationToken);

            var stored = await context.Positions.SingleAsync(cancellationToken);
            positionId = stored.Id;
            Assert.NotEqual(Guid.Empty, positionId);
            Assert.Equal("Developer", stored.Name);
            Assert.Equal("Builds software", stored.Description);
            Assert.Equal(2, stored.HierarchicalLevel);
        }

        await using (var context = new AppDbContext(options))
        {
            var repository = new PositionRepository(context);
            var position = await repository.GetByIdAsync(positionId, cancellationToken);
            Assert.NotNull(position);

            position.ChangeName("Senior Developer");
            position.ChangeHierarchicalLevel(3);
            await repository.UpdateAsync(position, cancellationToken);
        }

        await using (var context = new AppDbContext(options))
        {
            var repository = new PositionRepository(context);
            var updated = await repository.GetByIdAsync(positionId, cancellationToken);
            Assert.NotNull(updated);
            Assert.Equal("Senior Developer", updated.Name);
            Assert.Equal(3, updated.HierarchicalLevel);
            context.ChangeTracker.Clear();
            var all = await repository.GetAllAsync(cancellationToken);
            Assert.Single(all);
            Assert.Empty(context.ChangeTracker.Entries<Position>());
            var readOnly = await repository.GetByIdReadOnlyAsync(positionId, cancellationToken);
            Assert.NotNull(readOnly);
            Assert.Empty(context.ChangeTracker.Entries<Position>());

            await repository.RemoveAsync(positionId, cancellationToken);
        }

        await using (var context = new AppDbContext(options))
        {
            var repository = new PositionRepository(context);
            Assert.Null(await repository.GetByIdAsync(positionId, cancellationToken));
        }
    }
}
