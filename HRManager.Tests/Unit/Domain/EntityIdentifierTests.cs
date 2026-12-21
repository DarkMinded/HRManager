using HRManager.Domain.Entities;
using HRManager.Infrastructure.Context;
using Microsoft.EntityFrameworkCore;

namespace HRManager.Tests.Unit.Domain;

[Trait("Category", "Unit")]
public class EntityIdentifierTests
{
    [Fact]
    public void AllDomainEntitiesAreMappedAndUseGuidKeys()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql("Host=localhost;Database=unused")
            .Options;
        using var context = new AppDbContext(options);

        var mappedEntityTypes = context.Model.GetEntityTypes()
            .Where(entityType => typeof(Entity).IsAssignableFrom(entityType.ClrType))
            .Select(entityType => entityType.ClrType)
            .ToHashSet();
        var domainEntityTypes = typeof(Entity).Assembly
            .GetTypes()
            .Where(type => type.IsClass && !type.IsAbstract && typeof(Entity).IsAssignableFrom(type))
            .ToHashSet();

        Assert.Equal(domainEntityTypes.OrderBy(type => type.Name), mappedEntityTypes.OrderBy(type => type.Name));

        foreach (var entityType in context.Model.GetEntityTypes()
                     .Where(entityType => typeof(Entity).IsAssignableFrom(entityType.ClrType)))
        {
            var primaryKey = entityType.FindPrimaryKey();
            Assert.NotNull(primaryKey);
            Assert.All(primaryKey.Properties, property =>
                Assert.True(
                    property.ClrType == typeof(Guid),
                    $"{entityType.ClrType.Name}.{property.Name} should be Guid, but was {property.ClrType.Name}."));

            foreach (var foreignKey in entityType.GetForeignKeys())
            {
                Assert.All(foreignKey.Properties, property =>
                    Assert.True(
                        property.ClrType == typeof(Guid) || property.ClrType == typeof(Guid?),
                        $"{entityType.ClrType.Name}.{property.Name} should be Guid or Guid?, but was {property.ClrType.Name}."));
            }
        }
    }
}
