using HRManager.Application.Commands;
using HRManager.Application.Common;
using HRManager.Application.Security;
using HRManager.Tests.Support;

namespace HRManager.Tests.Unit.Application;

[Trait("Category", "Unit")]
public class CreateEmployeeHandlerTests
{
    [Fact]
    public async Task HandleAsyncWithValidCommandStoresEmployeeAndReturnsSuccess()
    {
        using var host = new TestApplicationHost();
        host.Authorize(PermissionCatalog.EmployeesWrite);
        var birthDate = new DateTime(1990, 5, 20);
        var command = new CreateEmployeeCommand
        {
            Name = "Jane Doe",
            BirthDate = birthDate
        };

        var result = await host.Mediator.Send(command, TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Empty(result.Errors);
        var employee = Assert.Single(host.Employees.Added);
        Assert.Equal("Jane Doe", employee.Name);
        Assert.Equal(birthDate, employee.BirthDate);
        Assert.Null(employee.TaxId);
        Assert.Null(employee.SocialSecurityNumber);
        var audit = Assert.Single(host.Audit.Entries);
        Assert.Equal("employees.create", audit.Action);
        Assert.Equal("Employee", audit.EntityType);
        Assert.Equal("Success", audit.Outcome.ToString());
        Assert.Equal(host.CurrentUser.UserId, audit.UserId);
        Assert.Equal(TestApplicationHost.UtcNow.UtcDateTime, audit.OccurredAtUtc);
    }

    [Fact]
    public async Task HandleAsyncWithInvalidCommandReturnsErrorsAndDoesNotStoreEmployee()
    {
        using var host = new TestApplicationHost();
        host.Authorize(PermissionCatalog.EmployeesWrite);
        var command = new CreateEmployeeCommand
        {
            Name = "Jane Doe",
            BirthDate = TestApplicationHost.UtcNow.UtcDateTime.Date.AddDays(1)
        };

        var result = await host.Mediator.Send(command, TestContext.Current.CancellationToken);

        Assert.False(result.IsSuccess);
        Assert.Equal(["Birth date cannot be in the future."], result.Errors.Select(error => error.Message));
        Assert.All(result.Errors, error => Assert.Equal(ResultErrorType.Validation, error.Type));
        Assert.Empty(host.Employees.Added);
        Assert.Empty(host.Audit.Entries);
    }

    [Fact]
    public async Task HandleAsyncWithoutPermissionIsForbiddenAndAudited()
    {
        using var host = new TestApplicationHost();
        host.Authorize();
        var command = new CreateEmployeeCommand
        {
            Name = "Jane Doe",
            BirthDate = new DateTime(1990, 5, 20)
        };

        var result = await host.Mediator.Send(command, TestContext.Current.CancellationToken);

        Assert.False(result.IsSuccess);
        Assert.True(result.IsForbidden);
        var error = Assert.Single(result.Errors);
        Assert.Equal(ResultErrorType.Forbidden, error.Type);
        Assert.Equal($"Permission '{PermissionCatalog.EmployeesWrite}' is required.", error.Message);
        Assert.Empty(host.Employees.Added);
        var audit = Assert.Single(host.Audit.Entries);
        Assert.Equal("authorization.denied", audit.Action);
        Assert.Equal("Denied", audit.Outcome.ToString());
        Assert.Equal(PermissionCatalog.EmployeesWrite, audit.EntityId);
        Assert.Equal(host.CurrentUser.UserId, audit.UserId);
    }

    [Fact]
    public async Task HandleAsyncWithoutAuthenticatedUserIsUnauthorizedAndAudited()
    {
        using var host = new TestApplicationHost();
        var command = new CreateEmployeeCommand
        {
            Name = "Jane Doe",
            BirthDate = new DateTime(1990, 5, 20)
        };

        var result = await host.Mediator.Send(command, TestContext.Current.CancellationToken);

        Assert.False(result.IsSuccess);
        var error = Assert.Single(result.Errors);
        Assert.Equal(ResultErrorType.Unauthorized, error.Type);
        Assert.Equal("Authentication required.", error.Message);
        Assert.Empty(host.Employees.Added);
        var audit = Assert.Single(host.Audit.Entries);
        Assert.Equal("authorization.denied", audit.Action);
        Assert.Equal("Denied", audit.Outcome.ToString());
        Assert.Null(audit.UserId);
    }
}
