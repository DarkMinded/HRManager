using System.Text.Json;
using HRManager.API.Endpoints;
using HRManager.Application.Common;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace HRManager.Tests.Unit.Api;

[Trait("Category", "Unit")]
public class ResultHttpExtensionsTests
{
    [Fact]
    public async Task SuccessfulResultsReturnExpectedStatusCodes()
    {
        var ok = await ExecuteAsync(Result.Success("value").ToHttpResult());
        Assert.Equal(StatusCodes.Status200OK, ok.StatusCode);
        Assert.Contains("value", ok.Body);

        var noContent = await ExecuteAsync(Result.Success().ToHttpResult());
        Assert.Equal(StatusCodes.Status204NoContent, noContent.StatusCode);
    }

    [Fact]
    public async Task ValidationFailureReturnsBadRequestWithErrors()
    {
        var response = await ExecuteAsync(
            Result.ValidationFailure(["First error.", "Second error."]).ToHttpResult());

        Assert.Equal(StatusCodes.Status400BadRequest, response.StatusCode);
        Assert.Contains("First error.", response.Body);
        Assert.Contains("Second error.", response.Body);
    }

    [Theory]
    [InlineData(ResultErrorType.Unauthorized, StatusCodes.Status401Unauthorized)]
    [InlineData(ResultErrorType.Forbidden, StatusCodes.Status403Forbidden)]
    [InlineData(ResultErrorType.NotFound, StatusCodes.Status404NotFound)]
    [InlineData(ResultErrorType.Conflict, StatusCodes.Status409Conflict)]
    [InlineData(ResultErrorType.Failure, StatusCodes.Status400BadRequest)]
    public async Task FailureTypesMapToHttpStatusCodes(ResultErrorType type, int expectedStatus)
    {
        var response = await ExecuteAsync(
            Result.Failure(new ResultError(type, "Failure message.")).ToHttpResult());

        Assert.Equal(expectedStatus, response.StatusCode);
        Assert.Contains("Failure message.", response.Body);
    }

    private static async Task<(int StatusCode, string Body)> ExecuteAsync(IResult result)
    {
        var context = new DefaultHttpContext();
        context.RequestServices = new ServiceCollection()
            .AddLogging()
            .AddProblemDetails()
            .BuildServiceProvider();
        context.Response.Body = new MemoryStream();

        await result.ExecuteAsync(context);

        context.Response.Body.Position = 0;
        using var reader = new StreamReader(context.Response.Body);
        var body = await reader.ReadToEndAsync(TestContext.Current.CancellationToken);
        return (context.Response.StatusCode, body);
    }
}
