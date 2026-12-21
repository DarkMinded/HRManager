using HRManager.Application.Commands;
using HRManager.Application.Services;
using HRManager.Tests.Support;

namespace HRManager.Tests.Unit.Application;

[Trait("Category", "Unit")]
public class CreateEmployeeHandlerTests
{
    [Fact]
    public async Task HandleAsyncWithValidCommandStoresEmployeeAndReturnsSuccess()
    {
        var repository = new RecordingEmployeeRepository();
        var handler = new CreateEmployeeHandler(repository);
        var birthDate = new DateTime(1990, 5, 20);
        var command = new CreateEmployeeCommand
        {
            Name = "Jane Doe",
            BirthDate = birthDate
        };

        var (success, errors) = await handler.HandleAsync(command);

        Assert.True(success);
        Assert.Empty(errors);
        var employee = Assert.Single(repository.Added);
        Assert.Equal("Jane Doe", employee.Name);
        Assert.Equal(birthDate, employee.BirthDate);
        Assert.Null(employee.TaxId);
        Assert.Null(employee.SocialSecurityNumber);
    }

    [Fact]
    public async Task HandleAsyncWithInvalidCommandReturnsErrorsAndDoesNotStoreEmployee()
    {
        var repository = new RecordingEmployeeRepository();
        var handler = new CreateEmployeeHandler(repository);
        var command = new CreateEmployeeCommand
        {
            Name = "Jane Doe",
            BirthDate = DateTime.Today.AddDays(1)
        };

        var (success, errors) = await handler.HandleAsync(command);

        Assert.False(success);
        Assert.Equal(["Birth date cannot be in the future."], errors);
        Assert.Empty(repository.Added);
    }
}
