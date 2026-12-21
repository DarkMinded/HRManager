using System.Globalization;
using HRManager.Application.Commands;
using HRManager.Application.Services;
using HRManager.Tests.Support;
using Reqnroll;

namespace HRManager.Tests.Acceptance.Steps;

[Binding]
public sealed class EmployeeCreationSteps
{
    private RecordingEmployeeRepository _repository = new();
    private CreateEmployeeCommand _command = new();
    private (bool success, List<string> errors) _result;

    [BeforeScenario]
    public void ResetRepository()
    {
        _repository = new RecordingEmployeeRepository();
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
        var handler = new CreateEmployeeHandler(_repository);
        _result = await handler.HandleAsync(_command);
    }

    [Then("the result is successful")]
    public void ThenTheResultIsSuccessful()
    {
        Assert.True(_result.success, string.Join("; ", _result.errors));
        Assert.Empty(_result.errors);
    }

    [Then(@"the result fails with ""(.*)""")]
    public void ThenTheResultFailsWith(string error)
    {
        Assert.False(_result.success);
        Assert.Equal([error], _result.errors);
    }

    [Then(@"the created employee has name ""(.*)"" and birth date ""(.*)""")]
    public void ThenTheCreatedEmployeeHasNameAndBirthDate(string name, string birthDate)
    {
        var employee = Assert.Single(_repository.Added);
        Assert.Equal(name, employee.Name);
        Assert.Equal(
            DateTime.ParseExact(birthDate, "yyyy-MM-dd", CultureInfo.InvariantCulture),
            employee.BirthDate);
    }

    [Then("no employee is created")]
    public void ThenNoEmployeeIsCreated()
    {
        Assert.Empty(_repository.Added);
    }
}
