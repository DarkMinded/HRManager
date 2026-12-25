using HRManager.Domain.Entities;

namespace HRManager.Tests.Unit.Domain;

[Trait("Category", "Unit")]
public class EntityContractTests
{
    private static readonly DateTime UtcNow = new(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc);

    public sealed record EntityFactory(string Name, Func<Entity> Create);

    private static readonly EntityFactory[] Factories =
    [
        new("Employee", () => new Employee("Jane Doe", new DateTime(1990, 5, 20))),
        new("Position", () => new Position("Developer", "Builds software")),
        new("Department", () => new Department("Engineering", "Builds products")),
        new("ContactType", () => new ContactType("Email")),
        new("Contact", () => new Contact(new ContactType("Email"), "jane@example.com")),
        new("Contract", () => new Contract("/contracts/1.pdf", "application/pdf", Guid.NewGuid(), UtcNow)),
        new("BaseSalary", () => new BaseSalary(Guid.NewGuid(), Guid.NewGuid(), 1000m)),
        new("Document", () => new Document("/documents/1.pdf", Guid.NewGuid(), UtcNow)),
        new("HREvent", () => new HREvent(Guid.NewGuid(), Guid.NewGuid(), UtcNow, UtcNow.AddHours(1), 0m)),
        new("HREventType", () => new HREventType("Vacation", "Annual leave", "#00FF00")),
        new("PermissionAction", () => new PermissionAction("Read")),
        new("Permission", () => new Permission("positions", new PermissionAction("Read"), "View positions")),
        new("RolePermission", () => new RolePermission(Guid.NewGuid(), Guid.NewGuid())),
        new("AuditOutcome", () => new AuditOutcome("Success")),
        new("AuditLog", () => new AuditLog("positions.create", "Position", null, new AuditOutcome("Success"), null, null, UtcNow, null)),
        new("TimesheetStatus", () => new TimesheetStatus("Draft")),
        new("Timesheet", () => new Timesheet(Guid.NewGuid(), new DateTime(2026, 1, 5, 0, 0, 0, DateTimeKind.Utc), new TimesheetStatus("Draft"))),
        new("TimesheetEntry", () =>
        {
            var timesheet = new Timesheet(Guid.NewGuid(), new DateTime(2026, 1, 5, 0, 0, 0, DateTimeKind.Utc), new TimesheetStatus("Draft"));
            return new TimesheetEntry(timesheet, new DateTime(2026, 1, 5, 0, 0, 0, DateTimeKind.Utc), 8m, "Development");
        }),
        new("IdentityProvider", () => new IdentityProvider("Google")),
        new("ConsentType", () => new ConsentType("PrivacyNotice")),
        new("ExternalIdentity", () => new ExternalIdentity(Guid.NewGuid(), new IdentityProvider("Google"), "subject")),
        new("UserConsent", () => new UserConsent(Guid.NewGuid(), new ConsentType("PrivacyNotice"), "2026-12-23")),
        new("PendingPasswordSetup", () => new PendingPasswordSetup(Guid.NewGuid())),
        new("JobRequestStatus", () => new JobRequestStatus("Submitted")),
        new("JobRequest", () => new JobRequest(
            Guid.NewGuid(),
            "Developer",
            "Build a product",
            "Team growth",
            new JobRequestStatus("Submitted"))),
        new("PositionApplicationStatus", () => new PositionApplicationStatus("Submitted")),
        new("PositionQuestion", () => new PositionQuestion(Guid.NewGuid(), "Why apply?", 0, true)),
        new("PositionApplication", () => new PositionApplication(
            Guid.NewGuid(),
            "Jane Doe",
            "jane@example.com",
            "+351 912 345 678",
            "jane.pdf",
            "Jane Doe CV",
            new PositionApplicationStatus("Submitted"))),
        new("PositionApplicationAnswer", () =>
        {
            var positionId = Guid.NewGuid();
            var question = new PositionQuestion(positionId, "Why apply?", 0, true);
            var application = new PositionApplication(
                positionId,
                "Jane Doe",
                "jane@example.com",
                null,
                null,
                null,
                new PositionApplicationStatus("Submitted"));
            return new PositionApplicationAnswer(application, question, "I like the role.");
        })
    ];

    public static TheoryData<EntityFactory> EntityFactories => new(Factories);

    [Theory]
    [MemberData(nameof(EntityFactories))]
    public void EveryEntityHonorsTheEntityContract(EntityFactory factory)
    {
        var entity = factory.Create();

        Assert.IsAssignableFrom<Entity>(entity);
        Assert.NotEqual(Guid.Empty, entity.Id);
        Assert.False(entity.IsDeleted);

        var userId = Guid.NewGuid();
        entity.SoftDelete(UtcNow, userId);
        Assert.True(entity.IsDeleted);
        Assert.Equal(UtcNow, entity.UpdatedAtUtc);
        Assert.Equal(userId, entity.UpdatedById);

        entity.Restore(UtcNow.AddMinutes(1), userId);
        Assert.False(entity.IsDeleted);
        Assert.Equal(UtcNow.AddMinutes(1), entity.UpdatedAtUtc);
        Assert.Equal(userId, entity.UpdatedById);
    }

    [Theory]
    [MemberData(nameof(EntityFactories))]
    public void EveryEntityRejectsNonUtcTimestamps(EntityFactory factory)
    {
        var entity = factory.Create();
        var local = UtcNow.ToLocalTime();
        Assert.NotEqual(DateTimeKind.Utc, local.Kind);

        Assert.Throws<ArgumentException>(() => entity.MarkCreated(local));
        Assert.Throws<ArgumentException>(() => entity.MarkUpdated(local));
        Assert.Throws<ArgumentException>(() => entity.SoftDelete(local));
        Assert.Throws<ArgumentException>(() => entity.Restore(local));
    }

    [Fact]
    public void EntityFactoriesCoverEveryConcreteDomainEntity()
    {
        var domainEntityTypes = typeof(Entity).Assembly
            .GetTypes()
            .Where(type => type.IsClass && !type.IsAbstract && typeof(Entity).IsAssignableFrom(type))
            .Select(type => type.Name)
            .OrderBy(name => name)
            .ToArray();
        var coveredTypes = Factories
            .Select(factory => factory.Name)
            .OrderBy(name => name)
            .ToArray();

        Assert.Equal(domainEntityTypes, coveredTypes);
    }
}
