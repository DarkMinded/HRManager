using HRManager.Application.Common;
using HRManager.Application.Security;
using HRManager.Domain.Interfaces;
using MediatR;

namespace HRManager.Application.JobRequests;

public sealed class ApproveJobRequestCommand
    : IRequest<Result>, IRequirePermission, IValidatable, IAuditedRequest, ITransactionalRequest
{
    public Guid Id { get; set; }

    public string PermissionKey => PermissionCatalog.JobRequestsExecute;
    public string AuditAction => "jobrequests.approve";
    public string EntityType => "JobRequest";

    public IReadOnlyList<ResultError> Validate(DateTime utcNow)
    {
        var errors = new List<ResultError>();
        JobRequestValidation.AddIdError(errors, Id);
        return errors;
    }
}

public sealed class RejectJobRequestCommand
    : IRequest<Result>, IRequirePermission, IValidatable, IAuditedRequest, ITransactionalRequest
{
    public Guid Id { get; set; }

    public string PermissionKey => PermissionCatalog.JobRequestsExecute;
    public string AuditAction => "jobrequests.reject";
    public string EntityType => "JobRequest";

    public IReadOnlyList<ResultError> Validate(DateTime utcNow)
    {
        var errors = new List<ResultError>();
        JobRequestValidation.AddIdError(errors, Id);
        return errors;
    }
}

public abstract class JobRequestReviewHandlerBase
{
    private readonly IJobRequestRepository _repository;
    private readonly IRecruitmentLookupRepository _lookups;
    private readonly ICurrentUser _currentUser;
    private readonly TimeProvider _timeProvider;

    protected JobRequestReviewHandlerBase(
        IJobRequestRepository repository,
        IRecruitmentLookupRepository lookups,
        ICurrentUser currentUser,
        TimeProvider timeProvider)
    {
        _repository = repository;
        _lookups = lookups;
        _currentUser = currentUser;
        _timeProvider = timeProvider;
    }

    protected async Task<Result> ReviewAsync(
        Guid id,
        string targetStatusName,
        CancellationToken cancellationToken)
    {
        var jobRequest = await _repository.GetByIdAsync(id, cancellationToken);
        if (jobRequest is null)
            return Result.NotFound("Job request not found.");

        if (!string.Equals(
                jobRequest.Status.Name,
                JobRequestStatusCatalog.Submitted,
                StringComparison.Ordinal))
        {
            return Result.Failure(new ResultError(
                ResultErrorType.Conflict,
                "Only submitted job requests can be reviewed."));
        }

        var status = await _lookups.GetJobRequestStatusAsync(targetStatusName, cancellationToken)
            ?? throw new InvalidOperationException(
                $"Job request status '{targetStatusName}' is not configured.");
        var userId = (await _currentUser.GetCurrentUserAsync(cancellationToken)).UserId!.Value;
        jobRequest.ChangeStatus(status, userId, _timeProvider.GetUtcNow().UtcDateTime);
        await _repository.UpdateAsync(jobRequest, cancellationToken);
        return Result.Success();
    }
}

public sealed class ApproveJobRequestHandler
    : JobRequestReviewHandlerBase, IRequestHandler<ApproveJobRequestCommand, Result>
{
    public ApproveJobRequestHandler(
        IJobRequestRepository repository,
        IRecruitmentLookupRepository lookups,
        ICurrentUser currentUser,
        TimeProvider timeProvider)
        : base(repository, lookups, currentUser, timeProvider)
    {
    }

    public Task<Result> Handle(ApproveJobRequestCommand request, CancellationToken cancellationToken) =>
        ReviewAsync(request.Id, JobRequestStatusCatalog.Approved, cancellationToken);
}

public sealed class RejectJobRequestHandler
    : JobRequestReviewHandlerBase, IRequestHandler<RejectJobRequestCommand, Result>
{
    public RejectJobRequestHandler(
        IJobRequestRepository repository,
        IRecruitmentLookupRepository lookups,
        ICurrentUser currentUser,
        TimeProvider timeProvider)
        : base(repository, lookups, currentUser, timeProvider)
    {
    }

    public Task<Result> Handle(RejectJobRequestCommand request, CancellationToken cancellationToken) =>
        ReviewAsync(request.Id, JobRequestStatusCatalog.Rejected, cancellationToken);
}
