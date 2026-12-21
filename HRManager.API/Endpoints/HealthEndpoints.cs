using HRManager.API.Health;

namespace HRManager.API.Endpoints;

public static class HealthEndpoints
{
    public static IEndpointRouteBuilder MapHealthEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/health/live", () => Results.Ok(new HealthResponse("Healthy")))
            .WithName("GetLiveness");
        endpoints.MapGet("/health/ready", CheckReadinessAsync)
            .WithName("GetReadiness");
        endpoints.MapGet("/health", CheckReadinessAsync)
            .WithName("GetHealth");

        return endpoints;
    }

    private static async Task<IResult> CheckReadinessAsync(
        IDatabaseReadinessProbe readinessProbe,
        CancellationToken cancellationToken)
    {
        var isReady = await readinessProbe.IsReadyAsync(cancellationToken);
        return isReady
            ? Results.Ok(new HealthResponse("Healthy"))
            : Results.Json(
                new HealthResponse("Unhealthy"),
                statusCode: StatusCodes.Status503ServiceUnavailable);
    }

    public sealed record HealthResponse(string Status);
}
