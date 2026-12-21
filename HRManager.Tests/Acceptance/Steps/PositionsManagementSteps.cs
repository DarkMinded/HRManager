using HRManager.Application.Common;
using HRManager.Application.Positions;
using HRManager.Application.Security;
using HRManager.Domain.Entities;
using HRManager.Tests.Support;
using Reqnroll;

namespace HRManager.Tests.Acceptance.Steps;

[Binding]
public sealed class PositionsManagementSteps : IDisposable
{
    private TestApplicationHost _host = new();
    private Result _result = Result.Success();
    private Guid _positionId;
    private PagedResult<PositionDto>? _page;

    [BeforeScenario]
    public void ResetHost()
    {
        _host.Dispose();
        _host = new TestApplicationHost();
    }

    [AfterScenario]
    public void DisposeHost() => _host.Dispose();

    [Given("an HR user with position write permission")]
    public void GivenAnHrUserWithPositionWritePermission() =>
        _host.Authorize(PermissionCatalog.PositionsWrite);

    [Given("an HR user with position write and execute permissions")]
    public void GivenAnHrUserWithPositionWriteAndExecutePermissions() =>
        _host.Authorize(PermissionCatalog.PositionsWrite, PermissionCatalog.PositionsExecute);

    [Given("an HR user with position read permission")]
    public void GivenAnHrUserWithPositionReadPermission() =>
        _host.Authorize(PermissionCatalog.PositionsRead);

    [Given("a signed-in user with position read permission only")]
    public void GivenASignedInUserWithPositionReadPermissionOnly() =>
        _host.Authorize(PermissionCatalog.PositionsRead);

    [Given(@"an existing position named ""(.*)""")]
    public void GivenAnExistingPositionNamed(string name)
    {
        var position = new Position(name, "Description", 1);
        _host.Positions.Items.Add(position);
        _positionId = position.Id;
    }

    [Given(@"existing positions ""(.*)"", ""(.*)"", and ""(.*)""")]
    public void GivenExistingPositions(string first, string second, string third)
    {
        _host.Positions.Items.AddRange(
        [
            new Position(first, "First role", 2),
            new Position(second, "Second role", 1),
            new Position(third, "Third role", 0)
        ]);
    }

    [When(@"the HR user creates a position named ""(.*)"" described ""(.*)"" at level (-?\d+)")]
    public async Task WhenTheHrUserCreatesAPosition(string name, string description, int level)
    {
        _result = await _host.Mediator.Send(
            new CreatePositionCommand { Name = name, Description = description, HierarchicalLevel = level },
            TestContext.Current.CancellationToken);
    }

    [When(@"the HR user updates the position to ""(.*)"" at level (-?\d+)")]
    public async Task WhenTheHrUserUpdatesThePosition(string name, int level)
    {
        _result = await _host.Mediator.Send(
            new UpdatePositionCommand
            {
                Id = _positionId,
                Name = name,
                Description = "Updated description",
                HierarchicalLevel = level
            },
            TestContext.Current.CancellationToken);
    }

    [When("the HR user deletes the position")]
    public async Task WhenTheHrUserDeletesThePosition()
    {
        _result = await _host.Mediator.Send(
            new DeletePositionCommand { Id = _positionId },
            TestContext.Current.CancellationToken);
    }

    [When("the HR user restores the position")]
    public async Task WhenTheHrUserRestoresThePosition()
    {
        _result = await _host.Mediator.Send(
            new RestorePositionCommand { Id = _positionId },
            TestContext.Current.CancellationToken);
    }

    [When(@"the HR user searches positions for ""(.*)"" on page (\d+) with page size (\d+)")]
    public async Task WhenTheHrUserSearchesPositions(string search, int page, int pageSize)
    {
        var result = await _host.Mediator.Send(
            new GetPositionsQuery { Search = search, Page = page, PageSize = pageSize },
            TestContext.Current.CancellationToken);
        _result = result;
        _page = result.Value;
    }

    [Then("the position result is successful")]
    public void ThenThePositionResultIsSuccessful()
    {
        Assert.True(_result.IsSuccess, string.Join("; ", _result.Errors.Select(error => error.Message)));
    }

    [Then("the position result is forbidden")]
    public void ThenThePositionResultIsForbidden()
    {
        Assert.False(_result.IsSuccess);
        Assert.True(_result.IsForbidden);
    }

    [Then("the position result fails validation")]
    public void ThenThePositionResultFailsValidation()
    {
        Assert.False(_result.IsSuccess);
        Assert.All(_result.Errors, error => Assert.Equal(ResultErrorType.Validation, error.Type));
    }

    [Then(@"the position list contains ""(.*)""")]
    public async Task ThenThePositionListContains(string name)
    {
        var positions = await _host.Positions.GetAllAsync(TestContext.Current.CancellationToken);
        Assert.Contains(positions, position => position.Name == name);
    }

    [Then("the position list is empty")]
    public async Task ThenThePositionListIsEmpty()
    {
        var positions = await _host.Positions.GetAllAsync(TestContext.Current.CancellationToken);
        Assert.Empty(positions);
    }

    [Then(@"the position page has (\d+) item and (\d+) total")]
    public void ThenThePositionPageHasItems(int items, int total)
    {
        Assert.NotNull(_page);
        Assert.Equal(items, _page.Items.Count);
        Assert.Equal(total, _page.TotalCount);
    }

    public void Dispose() => _host.Dispose();
}
