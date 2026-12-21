using HRManager.Application.Common;
using HRManager.Application.Security;
using HRManager.Domain.Interfaces;
using MediatR;

namespace HRManager.Application.Positions;

public sealed class GetDeletedPositionsQuery : IRequest<Result<IReadOnlyList<PositionDto>>>, IRequirePermission
{
    public string PermissionKey => PermissionCatalog.PositionsExecute;
}

public sealed class GetDeletedPositionsHandler : IRequestHandler<GetDeletedPositionsQuery, Result<IReadOnlyList<PositionDto>>>
{
    private readonly IPositionRepository _repository;

    public GetDeletedPositionsHandler(IPositionRepository repository)
    {
        _repository = repository;
    }

    public async Task<Result<IReadOnlyList<PositionDto>>> Handle(
        GetDeletedPositionsQuery request,
        CancellationToken cancellationToken)
    {
        var positions = await _repository.GetDeletedAsync(cancellationToken);
        IReadOnlyList<PositionDto> items = positions.Select(position => position.ToDto()).ToList();
        return Result.Success(items);
    }
}
