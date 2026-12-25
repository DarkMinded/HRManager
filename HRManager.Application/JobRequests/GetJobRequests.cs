using HRManager.Application.Common;
using HRManager.Application.Security;
using HRManager.Domain.Interfaces;
using MediatR;

namespace HRManager.Application.JobRequests;

public sealed record JobRequestDto(
    Guid Id,
    string Title,
    string Description,
    string Justification,
    string Status,
    Guid RequestedById,
    Guid? ReviewedById,
    DateTime? ReviewedAtUtc,
    DateTime SubmittedAtUtc);

public sealed class GetJobRequestsQuery
    : IRequest<Result<IReadOnlyList<JobRequestDto>>>, IRequirePermission
{
    public string PermissionKey => PermissionCatalog.JobRequestsRead;
}

public sealed class GetJobRequestsHandler
    : IRequestHandler<GetJobRequestsQuery, Result<IReadOnlyList<JobRequestDto>>>
{
    private readonly IJobRequestRepository _repository;

    public GetJobRequestsHandler(IJobRequestRepository repository)
    {
        _repository = repository;
    }

    public async Task<Result<IReadOnlyList<JobRequestDto>>> Handle(
        GetJobRequestsQuery request,
        CancellationToken cancellationToken)
    {
        var requests = await _repository.GetAllReadOnlyAsync(cancellationToken);
        IReadOnlyList<JobRequestDto> items = requests
            .Select(jobRequest => new JobRequestDto(
                jobRequest.Id,
                jobRequest.Title,
                jobRequest.Description,
                jobRequest.Justification,
                jobRequest.Status.Name,
                jobRequest.RequestedById,
                jobRequest.ReviewedById,
                jobRequest.ReviewedAtUtc,
                jobRequest.CreatedAtUtc))
            .ToList();
        return Result.Success(items);
    }
}
