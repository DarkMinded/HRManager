using HRManager.Application.Common;
using HRManager.Application.Security;
using HRManager.Domain.Entities;
using HRManager.Domain.Interfaces;
using MediatR;

namespace HRManager.Application.Positions;

public sealed class CreatePositionCommand : IRequest<Result<Guid>>, IRequirePermission, IValidatable, IAuditedRequest, ITransactionalRequest
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int HierarchicalLevel { get; set; }

    public string PermissionKey => PermissionCatalog.PositionsWrite;
    public string AuditAction => "positions.create";
    public string EntityType => "Position";

    public IReadOnlyList<ResultError> Validate(DateTime utcNow)
    {
        var errors = new List<ResultError>();
        PositionValidation.AddDetailsErrors(errors, Name, Description, HierarchicalLevel);
        return errors;
    }
}

public sealed class CreatePositionHandler : IRequestHandler<CreatePositionCommand, Result<Guid>>
{
    private readonly IPositionRepository _repository;

    public CreatePositionHandler(IPositionRepository repository)
    {
        _repository = repository;
    }

    public async Task<Result<Guid>> Handle(CreatePositionCommand request, CancellationToken cancellationToken)
    {
        var position = new Position(request.Name, request.Description, request.HierarchicalLevel);
        await _repository.AddAsync(position, cancellationToken);
        return Result.Success(position.Id);
    }
}
