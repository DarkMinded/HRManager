using HRManager.Application.Common;
using HRManager.Application.Security;
using HRManager.Domain.Entities;
using HRManager.Domain.Interfaces;
using MediatR;

namespace HRManager.Application.Positions;

public sealed record PositionQuestionDto(
    Guid Id,
    string Prompt,
    int DisplayOrder,
    bool IsRequired);

public sealed class PositionQuestionInput
{
    public string Prompt { get; set; } = string.Empty;
    public bool IsRequired { get; set; }
}

public sealed class GetPositionQuestionsQuery
    : IRequest<Result<IReadOnlyList<PositionQuestionDto>>>, IRequirePermission, IValidatable
{
    public Guid PositionId { get; set; }

    public string PermissionKey => PermissionCatalog.PositionsRead;

    public IReadOnlyList<ResultError> Validate(DateTime utcNow)
    {
        var errors = new List<ResultError>();
        PositionValidation.AddIdError(errors, PositionId);
        return errors;
    }
}

public sealed class GetPositionQuestionsHandler
    : IRequestHandler<GetPositionQuestionsQuery, Result<IReadOnlyList<PositionQuestionDto>>>
{
    private readonly IPositionRepository _repository;

    public GetPositionQuestionsHandler(IPositionRepository repository)
    {
        _repository = repository;
    }

    public async Task<Result<IReadOnlyList<PositionQuestionDto>>> Handle(
        GetPositionQuestionsQuery request,
        CancellationToken cancellationToken)
    {
        var position = await _repository.GetByIdReadOnlyAsync(request.PositionId, cancellationToken);
        if (position is null)
            return Result.NotFound<IReadOnlyList<PositionQuestionDto>>("Position not found.");

        var questions = await _repository.GetQuestionsAsync(position.Id, cancellationToken);
        IReadOnlyList<PositionQuestionDto> items = questions
            .OrderBy(question => question.DisplayOrder)
            .Select(question => new PositionQuestionDto(
                question.Id,
                question.Prompt,
                question.DisplayOrder,
                question.IsRequired))
            .ToList();
        return Result.Success(items);
    }
}

public sealed class SetPositionQuestionsCommand
    : IRequest<Result>, IRequirePermission, IValidatable, IAuditedRequest, ITransactionalRequest
{
    public Guid PositionId { get; set; }
    public IReadOnlyList<PositionQuestionInput> Questions { get; set; } = [];

    public string PermissionKey => PermissionCatalog.PositionsWrite;
    public string AuditAction => "positions.questions.update";
    public string EntityType => "Position";

    public IReadOnlyList<ResultError> Validate(DateTime utcNow)
    {
        var errors = new List<ResultError>();
        PositionValidation.AddIdError(errors, PositionId);
        foreach (var question in Questions)
        {
            if (string.IsNullOrWhiteSpace(question.Prompt))
                errors.Add(new ResultError(ResultErrorType.Validation, "Question prompt is required."));
        }

        var duplicatePrompts = Questions
            .Where(question => !string.IsNullOrWhiteSpace(question.Prompt))
            .GroupBy(question => question.Prompt.Trim(), StringComparer.OrdinalIgnoreCase)
            .Where(group => group.Count() > 1)
            .Select(group => group.Key)
            .ToList();
        if (duplicatePrompts.Count > 0)
            errors.Add(new ResultError(ResultErrorType.Validation, "Question prompts must be unique."));

        return errors;
    }
}

public sealed class SetPositionQuestionsHandler : IRequestHandler<SetPositionQuestionsCommand, Result>
{
    private readonly IPositionRepository _repository;

    public SetPositionQuestionsHandler(IPositionRepository repository)
    {
        _repository = repository;
    }

    public async Task<Result> Handle(
        SetPositionQuestionsCommand request,
        CancellationToken cancellationToken)
    {
        var position = await _repository.GetByIdAsync(request.PositionId, cancellationToken);
        if (position is null)
            return Result.NotFound("Position not found.");

        var questions = request.Questions
            .Select((question, index) => new PositionQuestion(
                position.Id,
                question.Prompt,
                index,
                question.IsRequired))
            .ToList();
        await _repository.ReplaceQuestionsAsync(position.Id, questions, cancellationToken);
        return Result.Success();
    }
}
