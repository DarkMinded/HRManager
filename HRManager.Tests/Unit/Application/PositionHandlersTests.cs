using HRManager.Application.Common;
using HRManager.Application.Positions;
using HRManager.Application.Security;
using HRManager.Domain.Entities;
using HRManager.Tests.Support;

namespace HRManager.Tests.Unit.Application;

[Trait("Category", "Unit")]
public class PositionHandlersTests
{
    [Fact]
    public async Task CreatePositionValidatesAuthorizesPersistsAndAudits()
    {
        using var host = new TestApplicationHost();
        host.Authorize(PermissionCatalog.PositionsWrite);

        var result = await host.Mediator.Send(
            new CreatePositionCommand
            {
                Name = " Developer ",
                Description = " Builds software ",
                HierarchicalLevel = 2
            },
            TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.NotEqual(Guid.Empty, result.Value);
        var position = Assert.Single(host.Positions.Items);
        Assert.Equal(result.Value, position.Id);
        Assert.Equal("Developer", position.Name);
        Assert.Equal("Builds software", position.Description);
        Assert.Equal(2, position.HierarchicalLevel);
        var audit = Assert.Single(host.Audit.Entries);
        Assert.Equal("positions.create", audit.Action);
        Assert.Equal("Position", audit.EntityType);
        Assert.Equal(AuditOutcomeCatalog.Success, audit.Outcome);
    }

    [Fact]
    public async Task CreatePositionRejectsInvalidInputAndMissingPermission()
    {
        using var host = new TestApplicationHost();
        host.Authorize(PermissionCatalog.PositionsWrite);

        var invalid = await host.Mediator.Send(
            new CreatePositionCommand { Name = " ", Description = "", HierarchicalLevel = -1 },
            TestContext.Current.CancellationToken);

        Assert.False(invalid.IsSuccess);
        Assert.Equal(3, invalid.Errors.Count);
        Assert.All(invalid.Errors, error => Assert.Equal(ResultErrorType.Validation, error.Type));
        Assert.Empty(host.Positions.Items);
        Assert.Empty(host.Audit.Entries);

        host.Authorize();
        var forbidden = await host.Mediator.Send(
            new CreatePositionCommand { Name = "Developer", Description = "Builds software" },
            TestContext.Current.CancellationToken);

        Assert.True(forbidden.IsForbidden);
        Assert.Empty(host.Positions.Items);
        var audit = Assert.Single(host.Audit.Entries);
        Assert.Equal(AuditOutcomeCatalog.Denied, audit.Outcome);
    }

    [Fact]
    public async Task GetPositionsFiltersAndPaginates()
    {
        using var host = new TestApplicationHost();
        host.Authorize(PermissionCatalog.PositionsRead);
        host.Positions.Items.AddRange(
        [
            new Position("Developer", "Builds software", 2),
            new Position("Designer", "Creates visuals", 1),
            new Position("Manager", "Leads teams", 0)
        ]);

        var all = await host.Mediator.Send(new GetPositionsQuery(), TestContext.Current.CancellationToken);
        Assert.True(all.IsSuccess);
        Assert.Equal(3, all.Value!.TotalCount);
        Assert.Equal(["Manager", "Designer", "Developer"], all.Value.Items.Select(item => item.Name));

        var filtered = await host.Mediator.Send(
            new GetPositionsQuery { Search = "Develop", Page = 1, PageSize = 1 },
            TestContext.Current.CancellationToken);
        Assert.True(filtered.IsSuccess);
        Assert.Equal(1, filtered.Value!.TotalCount);
        Assert.Equal("Developer", Assert.Single(filtered.Value.Items).Name);

        var invalid = await host.Mediator.Send(
            new GetPositionsQuery { Page = 0, PageSize = 101 },
            TestContext.Current.CancellationToken);
        Assert.False(invalid.IsSuccess);
        Assert.Equal(2, invalid.Errors.Count);
    }

    [Fact]
    public async Task GetPositionByIdReturnsPositionOrNotFound()
    {
        using var host = new TestApplicationHost();
        host.Authorize(PermissionCatalog.PositionsRead);
        var position = new Position("Developer", "Builds software", 2);
        host.Positions.Items.Add(position);

        var found = await host.Mediator.Send(
            new GetPositionByIdQuery { Id = position.Id },
            TestContext.Current.CancellationToken);
        Assert.True(found.IsSuccess);
        Assert.Equal(position.Id, found.Value!.Id);

        var missing = await host.Mediator.Send(
            new GetPositionByIdQuery { Id = Guid.NewGuid() },
            TestContext.Current.CancellationToken);
        Assert.False(missing.IsSuccess);
        Assert.Equal(ResultErrorType.NotFound, Assert.Single(missing.Errors).Type);

        var invalid = await host.Mediator.Send(
            new GetPositionByIdQuery { Id = Guid.Empty },
            TestContext.Current.CancellationToken);
        Assert.Equal(ResultErrorType.Validation, Assert.Single(invalid.Errors).Type);
    }

    [Fact]
    public async Task UpdatePositionChangesValuesAndHandlesMissingAndInvalid()
    {
        using var host = new TestApplicationHost();
        host.Authorize(PermissionCatalog.PositionsWrite);
        var position = new Position("Developer", "Builds software", 2);
        host.Positions.Items.Add(position);

        var updated = await host.Mediator.Send(
            new UpdatePositionCommand
            {
                Id = position.Id,
                Name = "Senior Developer",
                Description = "Builds and reviews software",
                HierarchicalLevel = 3
            },
            TestContext.Current.CancellationToken);

        Assert.True(updated.IsSuccess);
        Assert.Equal("Senior Developer", position.Name);
        Assert.Equal("Builds and reviews software", position.Description);
        Assert.Equal(3, position.HierarchicalLevel);
        Assert.Equal("positions.update", Assert.Single(host.Audit.Entries).Action);

        var missing = await host.Mediator.Send(
            new UpdatePositionCommand
            {
                Id = Guid.NewGuid(),
                Name = "Developer",
                Description = "Builds software"
            },
            TestContext.Current.CancellationToken);
        Assert.Equal(ResultErrorType.NotFound, Assert.Single(missing.Errors).Type);

        var invalid = await host.Mediator.Send(
            new UpdatePositionCommand { Id = Guid.Empty, Name = "", Description = "", HierarchicalLevel = -1 },
            TestContext.Current.CancellationToken);
        Assert.Equal(4, invalid.Errors.Count);
    }

    [Fact]
    public async Task DeletePositionSoftDeletesAndRestoreRestores()
    {
        using var host = new TestApplicationHost();
        host.Authorize(PermissionCatalog.PositionsExecute);
        var position = new Position("Developer", "Builds software", 2);
        host.Positions.Items.Add(position);

        var deleted = await host.Mediator.Send(
            new DeletePositionCommand { Id = position.Id },
            TestContext.Current.CancellationToken);
        Assert.True(deleted.IsSuccess);
        Assert.True(position.IsDeleted);
        Assert.Null(await host.Positions.GetByIdAsync(position.Id, TestContext.Current.CancellationToken));

        var missingDelete = await host.Mediator.Send(
            new DeletePositionCommand { Id = Guid.NewGuid() },
            TestContext.Current.CancellationToken);
        Assert.Equal(ResultErrorType.NotFound, Assert.Single(missingDelete.Errors).Type);

        var invalidDelete = await host.Mediator.Send(
            new DeletePositionCommand { Id = Guid.Empty },
            TestContext.Current.CancellationToken);
        Assert.Equal(ResultErrorType.Validation, Assert.Single(invalidDelete.Errors).Type);

        var restored = await host.Mediator.Send(
            new RestorePositionCommand { Id = position.Id },
            TestContext.Current.CancellationToken);
        Assert.True(restored.IsSuccess);
        Assert.False(position.IsDeleted);
        Assert.NotNull(await host.Positions.GetByIdAsync(position.Id, TestContext.Current.CancellationToken));

        var idempotentRestore = await host.Mediator.Send(
            new RestorePositionCommand { Id = position.Id },
            TestContext.Current.CancellationToken);
        Assert.True(idempotentRestore.IsSuccess);

        var missingRestore = await host.Mediator.Send(
            new RestorePositionCommand { Id = Guid.NewGuid() },
            TestContext.Current.CancellationToken);
        Assert.Equal(ResultErrorType.NotFound, Assert.Single(missingRestore.Errors).Type);

        var invalidRestore = await host.Mediator.Send(
            new RestorePositionCommand { Id = Guid.Empty },
            TestContext.Current.CancellationToken);
        Assert.Equal(ResultErrorType.Validation, Assert.Single(invalidRestore.Errors).Type);
    }

    [Fact]
    public async Task GetDeletedPositionsRequiresExecutePermissionAndReturnsDeletedPositions()
    {
        using var host = new TestApplicationHost();
        host.Authorize(PermissionCatalog.PositionsRead);
        var deleted = new Position("Developer", "Builds software", 2);
        deleted.SoftDelete(TestApplicationHost.UtcNow.UtcDateTime);
        host.Positions.Items.Add(deleted);
        host.Positions.Items.Add(new Position("Designer", "Creates visuals", 1));

        var forbidden = await host.Mediator.Send(
            new GetDeletedPositionsQuery(),
            TestContext.Current.CancellationToken);
        Assert.True(forbidden.IsForbidden);

        host.Authorize(PermissionCatalog.PositionsExecute);
        var result = await host.Mediator.Send(
            new GetDeletedPositionsQuery(),
            TestContext.Current.CancellationToken);
        Assert.True(result.IsSuccess);
        var position = Assert.Single(result.Value!);
        Assert.Equal("Developer", position.Name);
    }
}
