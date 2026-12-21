using HRManager.Application.Commands;

namespace HRManager.Tests.Unit.Application;

[Trait("Category", "Unit")]
public class CreateEmployeeCommandTests
{
    private static readonly DateTime UtcNow = new(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc);

    [Fact]
    public void ValidateWithValidDataReturnsNoErrors()
    {
        var command = new CreateEmployeeCommand
        {
            Name = "Jane Doe",
            BirthDate = new DateTime(1990, 5, 20)
        };

        var errors = command.Validate(UtcNow);

        Assert.Empty(errors);
    }

    [Fact]
    public void ValidateWithBirthDateTodayReturnsNoErrors()
    {
        var command = new CreateEmployeeCommand
        {
            Name = "Jane Doe",
            BirthDate = UtcNow.Date
        };

        Assert.Empty(command.Validate(UtcNow));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void ValidateWithBlankNameReturnsNameRequiredError(string name)
    {
        var command = new CreateEmployeeCommand
        {
            Name = name,
            BirthDate = new DateTime(1990, 5, 20)
        };

        var errors = command.Validate(UtcNow);

        Assert.Equal(["Name is required."], errors.Select(error => error.Message));
    }

    [Fact]
    public void ValidateWithFutureBirthDateReturnsFutureBirthDateError()
    {
        var command = new CreateEmployeeCommand
        {
            Name = "Jane Doe",
            BirthDate = UtcNow.Date.AddDays(1)
        };

        var errors = command.Validate(UtcNow);

        Assert.Equal(["Birth date cannot be in the future."], errors.Select(error => error.Message));
    }
}
