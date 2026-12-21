using HRManager.Domain.Entities;
using HRManager.Infrastructure.Context;
using HRManager.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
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
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseNpgsql(container.GetConnectionString())
                .Options;

            Guid positionId;
            await using (var context = new AppDbContext(options))
            {
                await context.Database.MigrateAsync(cancellationToken);
                var repository = new PositionRepository(context);
                await repository.AddAsync(new Position
                {
                    Name = "Developer",
                    Description = "Builds software",
                    HierarchicalLevel = 2
                });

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
                var position = await repository.GetByIdAsync(positionId);
                Assert.NotNull(position);

                position.Name = "Senior Developer";
                position.HierarchicalLevel = 3;
                await repository.UpdateAsync(position);
            }

            await using (var context = new AppDbContext(options))
            {
                var repository = new PositionRepository(context);
                var updated = await repository.GetByIdAsync(positionId);
                Assert.NotNull(updated);
                Assert.Equal("Senior Developer", updated.Name);
                Assert.Equal(3, updated.HierarchicalLevel);
                Assert.Single(await repository.GetAllAsync());

                await repository.RemoveAsync(positionId);
            }

            await using (var context = new AppDbContext(options))
            {
                var repository = new PositionRepository(context);
                Assert.Null(await repository.GetByIdAsync(positionId));
            }
        }
        finally
        {
            await container.DisposeAsync();
        }
    }
}
