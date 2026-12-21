using HRManager.Application.Common;
using HRManager.Application.Security;
using HRManager.Domain.Interfaces;
using MediatR;

namespace HRManager.Application.Positions;

public sealed class GetPositionByIdQuery : IRequest<Result<PositionDto>>, IRequirePermission, IValidatable
{
    public Guid Id { get; set; }

    public string PermissionKey => PermissionCatalog.PositionsRead;

    public IReadOnlyList<ResultError> Validate(DateTime utcNow)
    {
        var errors = new List<ResultError>();
        PositionValidation.AddIdError(errors, Id);
        return errors;
    }
}

public sealed class GetPositionByIdHandler : IRequestHandler<GetPositionByIdQuery, Result<PositionDto>>
{
    private readonly IPositionRepository _repository;

    public GetPositionByIdHandler(IPositionRepository repository)
    {
        _repository = repository;
    }

    public async Task<Result<PositionDto>> Handle(GetPositionByIdQuery request, CancellationToken cancellationToken)
    {
        var position = await _repository.GetByIdReadOnlyAsync(request.Id, cancellationToken);
        return position is null
            ? Result.Failure<PositionDto>(new ResultError(ResultErrorType.NotFound, "Position not found."))
            : Result.Success(position.ToDto());
    }
}
