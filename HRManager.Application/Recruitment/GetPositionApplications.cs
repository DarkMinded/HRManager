using HRManager.Application.Common;
using HRManager.Application.Security;
using HRManager.Domain.Interfaces;
using MediatR;

namespace HRManager.Application.Recruitment;

public sealed record PositionApplicationAnswerDto(
    Guid QuestionId,
    string QuestionPrompt,
    string AnswerText);

public sealed record PositionApplicationDto(
    Guid Id,
    Guid PositionId,
    string PositionName,
    string CandidateName,
    string Email,
    string Phone,
    string? CvFileName,
    string? CvText,
    string Status,
    DateTime SubmittedAtUtc,
    IReadOnlyList<PositionApplicationAnswerDto> Answers);

public sealed class GetPositionApplicationsQuery
    : IRequest<Result<IReadOnlyList<PositionApplicationDto>>>, IRequirePermission
{
    public string PermissionKey => PermissionCatalog.ApplicationsRead;
}

public sealed class GetPositionApplicationsHandler
    : IRequestHandler<GetPositionApplicationsQuery, Result<IReadOnlyList<PositionApplicationDto>>>
{
    private readonly IPositionApplicationRepository _repository;

    public GetPositionApplicationsHandler(IPositionApplicationRepository repository)
    {
        _repository = repository;
    }

    public async Task<Result<IReadOnlyList<PositionApplicationDto>>> Handle(
        GetPositionApplicationsQuery request,
        CancellationToken cancellationToken)
    {
        var applications = await _repository.GetAllReadOnlyAsync(cancellationToken);
        IReadOnlyList<PositionApplicationDto> items = applications
            .Select(item => new PositionApplicationDto(
                item.Application.Id,
                item.Application.PositionId,
                item.PositionName,
                item.Application.CandidateName,
                item.Application.Email,
                item.Application.Phone,
                item.Application.CvFileName,
                item.Application.CvText,
                item.Application.Status.Name,
                item.Application.CreatedAtUtc,
                item.Application.Answers
                    .Select(answer => new PositionApplicationAnswerDto(
                        answer.PositionQuestionId,
                        answer.QuestionPrompt,
                        answer.AnswerText))
                    .ToList()))
            .ToList();
        return Result.Success(items);
    }
}
