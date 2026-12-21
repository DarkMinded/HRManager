using HRManager.Application.Positions;
using HRManager.Application.Security;
using MediatR;

namespace HRManager.API.Endpoints;

public static class PositionEndpoints
{
    public static IEndpointRouteBuilder MapPositionEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/positions");

        group.MapGet("", async (
                IMediator mediator,
                string? search,
                int? page,
                int? pageSize,
                CancellationToken cancellationToken) =>
            (await mediator.Send(
                new GetPositionsQuery
                {
                    Search = search,
                    Page = page ?? 1,
                    PageSize = pageSize ?? 20
                },
                cancellationToken)).ToHttpResult())
            .RequireAuthorization(PermissionCatalog.PositionsRead);

        group.MapGet("/deleted", async (IMediator mediator, CancellationToken cancellationToken) =>
                (await mediator.Send(new GetDeletedPositionsQuery(), cancellationToken)).ToHttpResult())
            .RequireAuthorization(PermissionCatalog.PositionsExecute);

        group.MapGet("/{id:guid}", async (Guid id, IMediator mediator, CancellationToken cancellationToken) =>
                (await mediator.Send(new GetPositionByIdQuery { Id = id }, cancellationToken)).ToHttpResult())
            .RequireAuthorization(PermissionCatalog.PositionsRead);

        group.MapPost("", async (CreatePositionRequest request, IMediator mediator, CancellationToken cancellationToken) =>
            {
                var result = await mediator.Send(
                    new CreatePositionCommand
                    {
                        Name = request.Name,
                        Description = request.Description,
                        HierarchicalLevel = request.HierarchicalLevel
                    },
                    cancellationToken);
                return result.IsSuccess
                    ? Results.Created($"/api/positions/{result.Value}", result.Value)
                    : result.ToHttpResult();
            })
            .RequireAuthorization(PermissionCatalog.PositionsWrite);

        group.MapPut("/{id:guid}", async (
                Guid id,
                UpdatePositionRequest request,
                IMediator mediator,
                CancellationToken cancellationToken) =>
            {
                var result = await mediator.Send(
                    new UpdatePositionCommand
                    {
                        Id = id,
                        Name = request.Name,
                        Description = request.Description,
                        HierarchicalLevel = request.HierarchicalLevel
                    },
                    cancellationToken);
                return result.IsSuccess ? Results.NoContent() : result.ToHttpResult();
            })
            .RequireAuthorization(PermissionCatalog.PositionsWrite);

        group.MapDelete("/{id:guid}", async (Guid id, IMediator mediator, CancellationToken cancellationToken) =>
                (await mediator.Send(new DeletePositionCommand { Id = id }, cancellationToken)).ToHttpResult())
            .RequireAuthorization(PermissionCatalog.PositionsExecute);

        group.MapPost("/{id:guid}/restore", async (Guid id, IMediator mediator, CancellationToken cancellationToken) =>
                (await mediator.Send(new RestorePositionCommand { Id = id }, cancellationToken)).ToHttpResult())
            .RequireAuthorization(PermissionCatalog.PositionsExecute);

        return endpoints;
    }

    public sealed record CreatePositionRequest(string Name, string Description, int HierarchicalLevel);

    public sealed record UpdatePositionRequest(string Name, string Description, int HierarchicalLevel);
}
