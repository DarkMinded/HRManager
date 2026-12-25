using HRManager.Application.Common;
using HRManager.Application.Positions;
using HRManager.Application.Security;
using HRManager.Domain.Interfaces;
using MediatR;

namespace HRManager.Application.Recruitment;

public sealed record PositionApplicationFormDto(
    Guid PositionId,
    string PositionName,
    string Description,
    IReadOnlyList<PositionQuestionDto> Questions);

public sealed class GetPositionApplicationFormQuery
    : IRequest<Result<PositionApplicationFormDto>>, IRequirePermission, IValidatable
{
    public Guid PositionId { get; set; }

    public string PermissionKey => PermissionCatalog.ApplicationsWrite;

    public IReadOnlyList<ResultError> Validate(DateTime utcNow)
    {
        var errors = new List<ResultError>();
        PositionValidation.AddIdError(errors, PositionId);
        return errors;
    }
}

public sealed class GetPositionApplicationFormHandler
    : IRequestHandler<GetPositionApplicationFormQuery, Result<PositionApplicationFormDto>>
{
    private readonly IPositionRepository _repository;

    public GetPositionApplicationFormHandler(IPositionRepository repository)
    {
        _repository = repository;
    }

    public async Task<Result<PositionApplicationFormDto>> Handle(
        GetPositionApplicationFormQuery request,
        CancellationToken cancellationToken)
    {
        var position = await _repository.GetByIdReadOnlyAsync(request.PositionId, cancellationToken);
        if (position is null)
            return Result.NotFound<PositionApplicationFormDto>("Position not found.");

        var questions = await _repository.GetQuestionsAsync(position.Id, cancellationToken);
        var questionDtos = questions
            .OrderBy(question => question.DisplayOrder)
            .Select(question => new PositionQuestionDto(
                question.Id,
                question.Prompt,
                question.DisplayOrder,
                question.IsRequired))
            .ToList();
        return Result.Success(new PositionApplicationFormDto(
            position.Id,
            position.Name,
            position.Description,
            questionDtos));
    }
}
