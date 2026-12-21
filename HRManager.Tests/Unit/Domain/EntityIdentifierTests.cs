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
        var employee = new Employee("Jane Doe", new DateTime(1990, 5, 20));
        var contactType = new ContactType("Email") { Name = "Email" };
        var contact = new Contact(contactType, "jane@example.com") { ContactType = contactType };
        var position = new Position { Name = "Developer", Description = "Builds software" };
        var department = new Department { Name = "Engineering", Description = "Builds products" };

        Assert.False(employee.Id == Guid.Empty);
        Assert.False(contactType.Id == Guid.Empty);
        Assert.False(contact.Id == Guid.Empty);
        Assert.False(position.Id == Guid.Empty);
        Assert.False(department.Id == Guid.Empty);
    }
}
