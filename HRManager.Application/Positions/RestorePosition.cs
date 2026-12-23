using HRManager.Application.Common;
using HRManager.Application.Security;
using HRManager.Domain.Interfaces;
using MediatR;

namespace HRManager.Application.Positions;

public sealed class RestorePositionCommand : IRequest<Result>, IRequirePermission, IValidatable, IAuditedRequest, ITransactionalRequest
{
    public Guid Id { get; set; }

    public string PermissionKey => PermissionCatalog.PositionsExecute;
    public string AuditAction => "positions.restore";
    public string EntityType => "Position";

    public IReadOnlyList<ResultError> Validate(DateTime utcNow)
    {
        var errors = new List<ResultError>();
        PositionValidation.AddIdError(errors, Id);
        return errors;
    }
}

public sealed class RestorePositionHandler : IRequestHandler<RestorePositionCommand, Result>
{
    private readonly IPositionRepository _repository;
    private readonly ICurrentUser _currentUser;
    private readonly TimeProvider _timeProvider;

    public RestorePositionHandler(
        IPositionRepository repository,
        ICurrentUser currentUser,
        TimeProvider timeProvider)
    {
        _repository = repository;
        _currentUser = currentUser;
        _timeProvider = timeProvider;
    }

    public async Task<Result> Handle(RestorePositionCommand request, CancellationToken cancellationToken)
    {
        var position = await _repository.GetByIdIncludingDeletedAsync(request.Id, cancellationToken);
        if (position is null)
            return Result.NotFound("Position not found.");

        if (!position.IsDeleted)
            return Result.Success();

        var currentUser = await _currentUser.GetCurrentUserAsync(cancellationToken);
        position.Restore(_timeProvider.GetUtcNow().UtcDateTime, currentUser.UserId);
        await _repository.UpdateAsync(position, cancellationToken);
        return Result.Success();
    }
}
