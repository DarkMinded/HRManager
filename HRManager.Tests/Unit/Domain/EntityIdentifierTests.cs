using System.Reflection;
using HRManager.Domain.Entities;

namespace HRManager.Tests.Unit.Domain;

[Trait("Category", "Unit")]
public class EntityIdentifierTests
{
    [Fact]
    public void AllEntityIdentifiersAreGuids()
    {
        var entityTypes = typeof(Employee).Assembly
            .GetTypes()
            .Where(type => type.Namespace == typeof(Employee).Namespace && type.IsClass);

        var identifierProperties = entityTypes
            .SelectMany(type => type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(property => property.Name == "Id"
                    || property.Name == "DocId"
                    || (property.Name.EndsWith("Id", StringComparison.Ordinal)
                        && property.Name != "TaxId"))
                .Select(property => (type, property)))
            .ToList();

        Assert.NotEmpty(identifierProperties);
        Assert.All(identifierProperties, item =>
        {
            var propertyType = item.property.PropertyType;
            var isGuid = propertyType == typeof(Guid) || propertyType == typeof(Guid?);
            Assert.True(isGuid, $"{item.type.Name}.{item.property.Name} should be Guid or Guid?, but was {propertyType.Name}.");
        });
    }

    [Fact]
    public void NewEntitiesHaveNonEmptyIdentifiers()
    {
        var utcNow = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var contactType = new ContactType("Email");
        var employee = new Employee("Jane Doe", new DateTime(1990, 5, 20));
        var entities = new Entity[]
        {
            employee,
            contactType,
            new Contact(contactType, "jane@example.com"),
            new Position("Developer", "Builds software"),
            new Department("Engineering", "Builds products"),
            new Contract("/contracts/1.pdf", "application/pdf", employee.Id, utcNow),
            new BaseSalary(employee.Id, Guid.NewGuid(), 1000m),
            new Document("/documents/1.pdf", employee.Id, utcNow),
            new HREvent(employee.Id, Guid.NewGuid(), utcNow, utcNow.AddHours(1), 0m),
            new HREventType("Vacation", "Annual leave", "#00FF00")
        };

        Assert.All(entities, entity => Assert.False(entity.Id == Guid.Empty));
    }
}
