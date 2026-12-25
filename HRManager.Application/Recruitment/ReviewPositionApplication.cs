using HRManager.Application.Common;
using HRManager.Application.Security;
using HRManager.Domain.Interfaces;
using MediatR;

namespace HRManager.Application.Recruitment;

public sealed class ReviewPositionApplicationCommand
    : IRequest<Result>, IRequirePermission, IValidatable, IAuditedRequest, ITransactionalRequest
{
    public Guid Id { get; set; }
    public string Decision { get; set; } = string.Empty;

    public string PermissionKey => PermissionCatalog.ApplicationsExecute;
    public string AuditAction => "applications.review";
    public string EntityType => "PositionApplication";

    public IReadOnlyList<ResultError> Validate(DateTime utcNow)
    {
        var errors = new List<ResultError>();
        if (Id == Guid.Empty)
            errors.Add(new ResultError(ResultErrorType.Validation, "Application identifier is required."));

        if (Decision is not (ApplicationStatusCatalog.Reviewed or ApplicationStatusCatalog.Rejected))
        {
            errors.Add(new ResultError(
                ResultErrorType.Validation,
                $"Decision must be '{ApplicationStatusCatalog.Reviewed}' or '{ApplicationStatusCatalog.Rejected}'."));
        }

        return errors;
    }
}

public sealed class ReviewPositionApplicationHandler
    : IRequestHandler<ReviewPositionApplicationCommand, Result>
{
    private readonly IPositionApplicationRepository _repository;
    private readonly IRecruitmentLookupRepository _lookups;

    public ReviewPositionApplicationHandler(
        IPositionApplicationRepository repository,
        IRecruitmentLookupRepository lookups)
    {
        _repository = repository;
        _lookups = lookups;
    }

    public async Task<Result> Handle(
        ReviewPositionApplicationCommand request,
        CancellationToken cancellationToken)
    {
        var application = await _repository.GetByIdAsync(request.Id, cancellationToken);
        if (application is null)
            return Result.NotFound("Application not found.");

        if (!string.Equals(
                application.Status.Name,
                ApplicationStatusCatalog.Submitted,
                StringComparison.Ordinal))
        {
            return Result.Failure(new ResultError(
                ResultErrorType.Conflict,
                "Only submitted applications can be reviewed."));
        }

        var status = await _lookups.GetPositionApplicationStatusAsync(request.Decision, cancellationToken)
            ?? throw new InvalidOperationException(
                $"Application status '{request.Decision}' is not configured.");
        application.ChangeStatus(status);
        await _repository.UpdateAsync(application, cancellationToken);
        return Result.Success();
    }
}
