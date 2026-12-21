using HRManager.Application.Common;
using HRManager.Application.Security;
using HRManager.Domain.Interfaces;
using MediatR;

namespace HRManager.Application.Positions;

public sealed class DeletePositionCommand : IRequest<Result>, IRequirePermission, IValidatable, IAuditedRequest, ITransactionalRequest
{
    public Guid Id { get; set; }

    public string PermissionKey => PermissionCatalog.PositionsExecute;
    public string AuditAction => "positions.delete";
    public string EntityType => "Position";

    public IReadOnlyList<ResultError> Validate(DateTime utcNow)
    {
        var errors = new List<ResultError>();
        PositionValidation.AddIdError(errors, Id);
        return errors;
    }
}

public sealed class DeletePositionHandler : IRequestHandler<DeletePositionCommand, Result>
{
    private readonly IPositionRepository _repository;

    public DeletePositionHandler(IPositionRepository repository)
    {
        _repository = repository;
    }

    public async Task<Result> Handle(DeletePositionCommand request, CancellationToken cancellationToken)
    {
        var position = await _repository.GetByIdReadOnlyAsync(request.Id, cancellationToken);
        if (position is null)
            return Result.NotFound("Position not found.");

        await _repository.RemoveAsync(request.Id, cancellationToken);
        return Result.Success();
    }
}
