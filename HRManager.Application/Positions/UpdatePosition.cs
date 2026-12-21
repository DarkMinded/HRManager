using HRManager.Application.Common;
using HRManager.Application.Security;
using HRManager.Domain.Interfaces;
using MediatR;

namespace HRManager.Application.Positions;

public sealed class UpdatePositionCommand : IRequest<Result>, IRequirePermission, IValidatable, IAuditedRequest, ITransactionalRequest
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int HierarchicalLevel { get; set; }

    public string PermissionKey => PermissionCatalog.PositionsWrite;
    public string AuditAction => "positions.update";
    public string EntityType => "Position";

    public IReadOnlyList<ResultError> Validate(DateTime utcNow)
    {
        var errors = new List<ResultError>();
        PositionValidation.AddIdError(errors, Id);
        PositionValidation.AddDetailsErrors(errors, Name, Description, HierarchicalLevel);
        return errors;
    }
}

public sealed class UpdatePositionHandler : IRequestHandler<UpdatePositionCommand, Result>
{
    private readonly IPositionRepository _repository;

    public UpdatePositionHandler(IPositionRepository repository)
    {
        _repository = repository;
    }

    public async Task<Result> Handle(UpdatePositionCommand request, CancellationToken cancellationToken)
    {
        var position = await _repository.GetByIdAsync(request.Id, cancellationToken);
        if (position is null)
            return Result.NotFound("Position not found.");

        position.ChangeName(request.Name);
        position.ChangeDescription(request.Description);
        position.ChangeHierarchicalLevel(request.HierarchicalLevel);
        await _repository.UpdateAsync(position, cancellationToken);
        return Result.Success();
    }
}
