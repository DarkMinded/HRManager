using System.Globalization;
using HRManager.Application.Commands;
using HRManager.Application.Common;
using HRManager.Application.Security;
using HRManager.Tests.Support;
using Reqnroll;

namespace HRManager.Tests.Acceptance.Steps;

[Binding]
public sealed class EmployeeCreationSteps : IDisposable
{
    private TestApplicationHost _host = new();
    private CreateEmployeeCommand _command = new();
    private Result _result = Result.Success();

    [BeforeScenario]
    public void ResetHost()
    {
        _host.Dispose();
        _host = new TestApplicationHost();
    }

    [AfterScenario]
    public void DisposeHost()
    {
        _host.Dispose();
    }

    [Given("an HR user with employee write permission")]
    public void GivenAnHrUserWithEmployeeWritePermission()
    {
        _host.Authorize(PermissionCatalog.EmployeesWrite);
    }

    [Given("no user is signed in")]
    public void GivenNoUserIsSignedIn()
    {
        _host.CurrentUser.UserId = null;
        _host.CurrentUser.UserName = null;
    }

    [Given("a signed-in user without employee write permission")]
    public void GivenASignedInUserWithoutEmployeeWritePermission()
    {
        _host.Authorize();
    }

    [Given(@"a create employee command with name ""(.*)"" and birth date ""(.*)""")]
    public void GivenACreateEmployeeCommandWithNameAndBirthDate(string name, string birthDate)
    {
        _command = new CreateEmployeeCommand
        {
            Name = name,
            BirthDate = DateTime.ParseExact(birthDate, "yyyy-MM-dd", CultureInfo.InvariantCulture)
        };
    }

    [When("the create employee command is handled")]
    public async Task WhenTheCreateEmployeeCommandIsHandled()
    {
        _result = await _host.Mediator.Send(_command, TestContext.Current.CancellationToken);
    }

    [Then("the result is successful")]
    public void ThenTheResultIsSuccessful()
    {
        Assert.True(_result.IsSuccess, string.Join("; ", _result.Errors.Select(error => error.Message)));
        Assert.Empty(_result.Errors);
    }

    [Then(@"the result fails with ""(.*)""")]
    public void ThenTheResultFailsWith(string error)
    {
        Assert.False(_result.IsSuccess);
        Assert.Equal([error], _result.Errors.Select(resultError => resultError.Message));
    }

    [Then(@"the created employee has name ""(.*)"" and birth date ""(.*)""")]
    public void ThenTheCreatedEmployeeHasNameAndBirthDate(string name, string birthDate)
    {
        var employee = Assert.Single(_host.Employees.Added);
        Assert.Equal(name, employee.Name);
        Assert.Equal(
            DateTime.ParseExact(birthDate, "yyyy-MM-dd", CultureInfo.InvariantCulture),
            employee.BirthDate);
    }

    [Then("no employee is created")]
    public void ThenNoEmployeeIsCreated()
    {
        Assert.Empty(_host.Employees.Added);
    }

    [Then("the denial is audited")]
    public void ThenTheDenialIsAudited()
    {
        var audit = Assert.Single(_host.Audit.Entries);
        Assert.Equal("authorization.denied", audit.Action);
        Assert.Equal(Domain.Entities.AuditOutcome.Denied, audit.Outcome);
    }

    public void Dispose() => _host.Dispose();
}
