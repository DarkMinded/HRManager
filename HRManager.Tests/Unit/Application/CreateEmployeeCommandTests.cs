using HRManager.Application.Commands;

namespace HRManager.Tests.Unit.Application;

[Trait("Category", "Unit")]
public class CreateEmployeeCommandTests
{
    [Fact]
    public void IsValidWithValidDataReturnsTrueAndNoErrors()
    {
        var command = new CreateEmployeeCommand
        {
            Name = "Jane Doe",
            BirthDate = new DateTime(1990, 5, 20)
        };

        var isValid = command.IsValid(out var errors);

        Assert.True(isValid);
        Assert.Empty(errors);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void IsValidWithBlankNameReturnsNameRequiredError(string name)
    {
        var command = new CreateEmployeeCommand
        {
            Name = name,
            BirthDate = new DateTime(1990, 5, 20)
        };

        var isValid = command.IsValid(out var errors);

        Assert.False(isValid);
        Assert.Equal(["Name is required."], errors);
    }

    [Fact]
    public void IsValidWithFutureBirthDateReturnsFutureBirthDateError()
    {
        var command = new CreateEmployeeCommand
        {
            Name = "Jane Doe",
            BirthDate = DateTime.Today.AddDays(1)
        };

        var isValid = command.IsValid(out var errors);

        Assert.False(isValid);
        Assert.Equal(["Birth date cannot be in the future."], errors);
    }
}
