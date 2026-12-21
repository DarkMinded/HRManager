using HRManager.Domain.Entities;

namespace HRManager.Tests.Unit.Domain;

[Trait("Category", "Unit")]
public class EntityTests
{
    private sealed class TestEntity : Entity;

    [Fact]
    public void NewEntityHasGuidAndEmptyAuditState()
    {
        var entity = new TestEntity();

        Assert.NotEqual(Guid.Empty, entity.Id);
        Assert.False(entity.IsDeleted);
        Assert.Equal(default, entity.CreatedAtUtc);
        Assert.Null(entity.CreatedById);
        Assert.Null(entity.UpdatedAtUtc);
        Assert.Null(entity.UpdatedById);
    }

    [Fact]
    public void MarkCreatedSetsCreationAuditAndAcceptsUserId()
    {
        var entity = new TestEntity();
        var now = new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc);
        var userId = Guid.NewGuid();

        entity.MarkCreated(now, userId);

        Assert.Equal(now, entity.CreatedAtUtc);
        Assert.Equal(userId, entity.CreatedById);
    }

    [Fact]
    public void MarkUpdatedSetsUpdateAuditAndAcceptsNullUserId()
    {
        var entity = new TestEntity();
        var now = new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc);

        entity.MarkUpdated(now);

        Assert.Equal(now, entity.UpdatedAtUtc);
        Assert.Null(entity.UpdatedById);
    }

    [Fact]
    public void SoftDeleteMarksDeletedAndRestoreClearsIt()
    {
        var entity = new TestEntity();
        var now = new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc);

        entity.SoftDelete(now);
        Assert.True(entity.IsDeleted);
        Assert.Equal(now, entity.UpdatedAtUtc);

        entity.Restore(now.AddMinutes(1));
        Assert.False(entity.IsDeleted);
        Assert.Equal(now.AddMinutes(1), entity.UpdatedAtUtc);
    }

    [Fact]
    public void NonUtcTimestampIsRejected()
    {
        var entity = new TestEntity();
        var local = new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Local);

        Assert.Throws<ArgumentException>(() => entity.MarkCreated(local));
        Assert.Throws<ArgumentException>(() => entity.MarkUpdated(local));
        Assert.Throws<ArgumentException>(() => entity.SoftDelete(local));
        Assert.Throws<ArgumentException>(() => entity.Restore(local));
    }
}

[Trait("Category", "Unit")]
public class DomainEntityInvariantTests
{
    private static readonly DateTime UtcNow = new(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc);

    [Fact]
    public void EmployeeValidatesAndChangesPersonData()
    {
        var employee = new Employee("  Jane Doe  ", new DateTime(1990, 5, 20), new DateTime(2024, 1, 1));

        Assert.Equal("Jane Doe", employee.Name);
        Assert.Equal(new DateTime(1990, 5, 20), employee.BirthDate);
        Assert.Equal(new DateTime(2024, 1, 1), employee.HireDate);
        Assert.Throws<ArgumentException>(() => employee.ChangeName(" "));
        employee.ChangeName(" Jane Smith ");
        Assert.Equal("Jane Smith", employee.Name);

        employee.ChangeTaxId(" 123 ");
        Assert.Equal("123", employee.TaxId);
        employee.ChangeTaxId(" ");
        Assert.Null(employee.TaxId);

        employee.ChangeSocialSecurityNumber(" 456 ");
        Assert.Equal("456", employee.SocialSecurityNumber);
        employee.ChangeSocialSecurityNumber(null);
        Assert.Null(employee.SocialSecurityNumber);
    }

    [Fact]
    public void EmployeeDefaultsHireDateToUtcNow()
    {
        var before = DateTime.UtcNow;
        var employee = new Employee("Jane Doe", new DateTime(1990, 5, 20));
        var after = DateTime.UtcNow;

        Assert.InRange(employee.HireDate, before, after);
    }

    [Fact]
    public void EmployeeAssignmentsAndTerminationEnforceRules()
    {
        var employee = new Employee("Jane Doe", new DateTime(1990, 5, 20), new DateTime(2024, 1, 1));
        var position = new Position("Developer", "Builds software");
        var department = new Department("Engineering", "Builds products");

        employee.AssignPosition(position);
        Assert.Same(position, employee.Position);
        Assert.Equal(position.Id, employee.PositionId);
        employee.AssignPosition(null);
        Assert.Null(employee.Position);
        Assert.Null(employee.PositionId);

        employee.AssignDepartment(department);
        Assert.Same(department, employee.Department);
        Assert.Equal(department.Id, employee.DepartmentId);
        employee.AssignDepartment(null);
        Assert.Null(employee.Department);
        Assert.Null(employee.DepartmentId);

        Assert.Throws<ArgumentException>(() => employee.Terminate(new DateTime(2023, 12, 31)));
        employee.Terminate(new DateTime(2024, 6, 1));
        Assert.Equal(new DateTime(2024, 6, 1), employee.TerminationDate);
    }

    [Fact]
    public void ContactValidatesValuesAndAssignsRelationships()
    {
        var type = new ContactType(" Email ");
        var contact = new Contact(type, "  jane@example.com  ") { IsPrimary = true };
        var employee = new Employee("Jane Doe", new DateTime(1990, 5, 20));

        Assert.Equal("Email", type.Name);
        Assert.Equal("jane@example.com", contact.Value);
        Assert.Same(type, contact.ContactType);
        Assert.Equal(type.Id, contact.ContactTypeId);
        Assert.True(contact.IsPrimary);

        Assert.Throws<ArgumentException>(() => new ContactType(" "));
        Assert.Throws<ArgumentException>(() => new Contact(type, " "));
        Assert.Throws<ArgumentNullException>(() => new Contact(null!, "value"));
        Assert.Throws<ArgumentException>(() => contact.ChangeValue(""));
        Assert.Throws<ArgumentNullException>(() => contact.ChangeContactType(null!));

        contact.ChangeValue(" new@example.com ");
        Assert.Equal("new@example.com", contact.Value);
        var newType = new ContactType("Phone");
        contact.ChangeContactType(newType);
        Assert.Same(newType, contact.ContactType);
        Assert.Equal(newType.Id, contact.ContactTypeId);

        contact.AssignEmployee(employee);
        Assert.Same(employee, contact.Employee);
        Assert.Equal(employee.Id, contact.EmployeeId);
        contact.AssignEmployee(null);
        Assert.Null(contact.Employee);
        Assert.Null(contact.EmployeeId);
    }

    [Fact]
    public void PositionValidatesAndUpdates()
    {
        var position = new Position("  Developer ", " Builds software ", 2);

        Assert.Equal("Developer", position.Name);
        Assert.Equal("Builds software", position.Description);
        Assert.Equal(2, position.HierarchicalLevel);
        Assert.Empty(position.Employees);

        Assert.Throws<ArgumentException>(() => new Position("", "description"));
        Assert.Throws<ArgumentException>(() => new Position("name", ""));
        Assert.Throws<ArgumentOutOfRangeException>(() => new Position("name", "description", -1));
        Assert.Throws<ArgumentException>(() => position.ChangeName(" "));
        Assert.Throws<ArgumentException>(() => position.ChangeDescription(" "));
        Assert.Throws<ArgumentOutOfRangeException>(() => position.ChangeHierarchicalLevel(-1));

        position.ChangeName(" Senior ");
        position.ChangeDescription(" Leads ");
        position.ChangeHierarchicalLevel(3);
        Assert.Equal("Senior", position.Name);
        Assert.Equal("Leads", position.Description);
        Assert.Equal(3, position.HierarchicalLevel);
    }

    [Fact]
    public void DepartmentValidatesAndAssignsHead()
    {
        var department = new Department(" Engineering ", " Builds products ");
        var employee = new Employee("Jane Doe", new DateTime(1990, 5, 20));

        Assert.Equal("Engineering", department.Name);
        Assert.Equal("Builds products", department.Description);
        Assert.Empty(department.Employees);

        Assert.Throws<ArgumentException>(() => new Department("", "description"));
        Assert.Throws<ArgumentException>(() => new Department("name", ""));
        Assert.Throws<ArgumentException>(() => department.ChangeName(" "));
        Assert.Throws<ArgumentException>(() => department.ChangeDescription(" "));

        department.ChangeName(" Platform ");
        department.ChangeDescription(" Runs platform ");
        Assert.Equal("Platform", department.Name);
        Assert.Equal("Runs platform", department.Description);

        department.AssignHeadOfDepartment(employee);
        Assert.Same(employee, department.HeadOfDepartment);
        Assert.Equal(employee.Id, department.HeadOfDepartmentId);
        department.AssignHeadOfDepartment(null);
        Assert.Null(department.HeadOfDepartment);
        Assert.Null(department.HeadOfDepartmentId);
    }

    [Fact]
    public void ContractValidatesAndMarksSaved()
    {
        var employeeId = Guid.NewGuid();
        var savedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var contract = new Contract(" /docs/contract.pdf ", " application/pdf ", employeeId, savedAt);

        Assert.Equal("/docs/contract.pdf", contract.RelativePath);
        Assert.Equal("application/pdf", contract.MimeType);
        Assert.Equal(employeeId, contract.EmployeeId);
        Assert.Equal(savedAt, contract.LastSaved);

        Assert.Throws<ArgumentException>(() => new Contract("", "application/pdf", employeeId, savedAt));
        Assert.Throws<ArgumentException>(() => new Contract("/path", "", employeeId, savedAt));
        Assert.Throws<ArgumentException>(() => new Contract("/path", "application/pdf", Guid.Empty, savedAt));

        contract.MarkSaved(savedAt.AddDays(1));
        Assert.Equal(savedAt.AddDays(1), contract.LastSaved);
    }

    [Fact]
    public void BaseSalaryValidatesAndUpdatesMoney()
    {
        var salary = new BaseSalary(Guid.NewGuid(), Guid.NewGuid(), 1000m);

        Assert.Equal(1000m, salary.Money);
        Assert.Throws<ArgumentException>(() => new BaseSalary(Guid.Empty, Guid.NewGuid(), 1m));
        Assert.Throws<ArgumentException>(() => new BaseSalary(Guid.NewGuid(), Guid.Empty, 1m));
        Assert.Throws<ArgumentOutOfRangeException>(() => new BaseSalary(Guid.NewGuid(), Guid.NewGuid(), -1m));
        Assert.Throws<ArgumentOutOfRangeException>(() => salary.ChangeMoney(-1m));

        salary.ChangeMoney(2000m);
        Assert.Equal(2000m, salary.Money);
    }

    [Fact]
    public void DocumentValidatesAndUpdatesMetadata()
    {
        var creatorId = Guid.NewGuid();
        var document = new Document(" /docs/file.pdf ", creatorId, UtcNow);

        Assert.Equal("/docs/file.pdf", document.FullPath);
        Assert.Equal(creatorId, document.CreatedById);
        Assert.Equal(UtcNow, document.CreatedAtUtc);
        Assert.Null(document.UpdatedAtUtc);
        Assert.Null(document.UpdatedById);
        Assert.Null(document.Notes);

        Assert.Throws<ArgumentException>(() => new Document(" ", creatorId, UtcNow));
        Assert.Throws<ArgumentException>(() => new Document("/docs/file.pdf", Guid.Empty, UtcNow));
        Assert.Throws<ArgumentException>(() => document.UpdateNotes("notes", Guid.Empty, UtcNow));

        document.UpdateNotes("  note  ", creatorId, UtcNow.AddHours(1));
        Assert.Equal("note", document.Notes);
        Assert.Equal(UtcNow.AddHours(1), document.UpdatedAtUtc);
        Assert.Equal(creatorId, document.UpdatedById);
        document.UpdateNotes(" ", creatorId, UtcNow.AddHours(2));
        Assert.Null(document.Notes);

        var hrEvent = new HREvent(Guid.NewGuid(), Guid.NewGuid(), UtcNow, UtcNow.AddHours(1), 0m);
        document.AttachToEvent(hrEvent);
        Assert.Same(hrEvent, document.HREvent);
        Assert.Equal(hrEvent.Id, document.HREventId);
        document.AttachToEvent(null);
        Assert.Null(document.HREvent);
        Assert.Null(document.HREventId);
    }

    [Fact]
    public void HREventValidatesAndManagesDocuments()
    {
        var employeeId = Guid.NewGuid();
        var eventTypeId = Guid.NewGuid();
        var hrEvent = new HREvent(employeeId, eventTypeId, UtcNow, UtcNow.AddHours(2), 10m, "  notes  ");

        Assert.Equal(employeeId, hrEvent.EmployeeId);
        Assert.Equal(eventTypeId, hrEvent.EventTypeId);
        Assert.Equal(UtcNow, hrEvent.StartDateTime);
        Assert.Equal(UtcNow.AddHours(2), hrEvent.EndDateTime);
        Assert.Equal(10m, hrEvent.Money);
        Assert.Equal("notes", hrEvent.Notes);

        Assert.Throws<ArgumentException>(() => new HREvent(Guid.Empty, eventTypeId, UtcNow, UtcNow.AddHours(1), 0m));
        Assert.Throws<ArgumentException>(() => new HREvent(employeeId, Guid.Empty, UtcNow, UtcNow.AddHours(1), 0m));
        Assert.Throws<ArgumentException>(() => new HREvent(employeeId, eventTypeId, UtcNow, UtcNow, 0m));
        Assert.Throws<ArgumentOutOfRangeException>(() => new HREvent(employeeId, eventTypeId, UtcNow, UtcNow.AddHours(1), -1m));
        Assert.Throws<ArgumentOutOfRangeException>(() => hrEvent.ChangeMoney(-1m));
        Assert.Throws<ArgumentNullException>(() => hrEvent.AddDocument(null!));

        hrEvent.ChangeMoney(20m);
        hrEvent.UpdateNotes(" ");
        Assert.Equal(20m, hrEvent.Money);
        Assert.Null(hrEvent.Notes);

        var document = new Document("/docs/file.pdf", Guid.NewGuid(), UtcNow);
        hrEvent.AddDocument(document);
        Assert.Contains(document, hrEvent.Documents);
        Assert.Same(hrEvent, document.HREvent);
    }

    [Fact]
    public void HREventTypeValidatesAndUpdates()
    {
        var eventType = new HREventType(" Vacation ", " Annual leave ", " #00FF00 ", true);

        Assert.Equal("Vacation", eventType.Name);
        Assert.Equal("Annual leave", eventType.Description);
        Assert.Equal("#00FF00", eventType.Color);
        Assert.True(eventType.WithMoney);
        Assert.Empty(eventType.Events);

        Assert.Throws<ArgumentException>(() => new HREventType("", "description", "color"));
        Assert.Throws<ArgumentException>(() => new HREventType("name", "", "color"));
        Assert.Throws<ArgumentException>(() => new HREventType("name", "description", ""));
        Assert.Throws<ArgumentException>(() => eventType.ChangeName(" "));
        Assert.Throws<ArgumentException>(() => eventType.ChangeDescription(" "));
        Assert.Throws<ArgumentException>(() => eventType.ChangeColor(" "));

        eventType.ChangeName(" Sick ");
        eventType.ChangeDescription(" Sick leave ");
        eventType.ChangeColor(" #FF0000 ");
        eventType.SetWithMoney(false);
        Assert.Equal("Sick", eventType.Name);
        Assert.Equal("Sick leave", eventType.Description);
        Assert.Equal("#FF0000", eventType.Color);
        Assert.False(eventType.WithMoney);
    }
}
