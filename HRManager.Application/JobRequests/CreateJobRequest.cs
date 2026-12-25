using HRManager.Application.Common;
using HRManager.Application.Security;
using HRManager.Domain.Entities;
using HRManager.Domain.Interfaces;
using MediatR;

namespace HRManager.Application.JobRequests;

public sealed class CreateJobRequestCommand
    : IRequest<Result<Guid>>, IRequirePermission, IValidatable, IAuditedRequest, ITransactionalRequest
{
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Justification { get; set; } = string.Empty;

    public string PermissionKey => PermissionCatalog.JobRequestsWrite;
    public string AuditAction => "jobrequests.create";
    public string EntityType => "JobRequest";

    public IReadOnlyList<ResultError> Validate(DateTime utcNow)
    {
        var errors = new List<ResultError>();
        JobRequestValidation.AddDetailsErrors(errors, Title, Description, Justification);
        return errors;
    }
}

public sealed class CreateJobRequestHandler : IRequestHandler<CreateJobRequestCommand, Result<Guid>>
{
    private readonly IJobRequestRepository _repository;
    private readonly IRecruitmentLookupRepository _lookups;
    private readonly ICurrentUser _currentUser;

    public CreateJobRequestHandler(
        IJobRequestRepository repository,
        IRecruitmentLookupRepository lookups,
        ICurrentUser currentUser)
    {
        _repository = repository;
        _lookups = lookups;
        _currentUser = currentUser;
    }

    public async Task<Result<Guid>> Handle(
        CreateJobRequestCommand request,
        CancellationToken cancellationToken)
    {
        var userId = (await _currentUser.GetCurrentUserAsync(cancellationToken)).UserId!.Value;
        var status = await _lookups.GetJobRequestStatusAsync(
            JobRequestStatusCatalog.Submitted,
            cancellationToken)
            ?? throw new InvalidOperationException(
                $"Job request status '{JobRequestStatusCatalog.Submitted}' is not configured.");
        var jobRequest = new JobRequest(
            userId,
            request.Title,
            request.Description,
            request.Justification,
            status);
        await _repository.AddAsync(jobRequest, cancellationToken);
        return Result.Success(jobRequest.Id);
    }
}
