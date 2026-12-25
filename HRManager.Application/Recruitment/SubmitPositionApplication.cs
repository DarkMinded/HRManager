using HRManager.Application.Common;
using HRManager.Application.Security;
using HRManager.Domain.Entities;
using HRManager.Domain.Interfaces;
using MediatR;

namespace HRManager.Application.Recruitment;

public sealed class PositionApplicationAnswerInput
{
    public Guid QuestionId { get; set; }
    public string AnswerText { get; set; } = string.Empty;
}

public sealed class SubmitPositionApplicationCommand
    : IRequest<Result<Guid>>, IRequirePermission, IValidatable, IAuditedRequest, ITransactionalRequest
{
    public Guid PositionId { get; set; }
    public string CandidateName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string? CvFileName { get; set; }
    public string? CvText { get; set; }
    public IReadOnlyList<PositionApplicationAnswerInput> Answers { get; set; } = [];

    public string PermissionKey => PermissionCatalog.ApplicationsWrite;
    public string AuditAction => "applications.submit";
    public string EntityType => "PositionApplication";

    public IReadOnlyList<ResultError> Validate(DateTime utcNow)
    {
        var errors = new List<ResultError>();
        if (PositionId == Guid.Empty)
            errors.Add(new ResultError(ResultErrorType.Validation, "Position identifier is required."));
        RecruitmentValidation.AddCandidateErrors(errors, CandidateName, Email, Phone);
        if (Answers.Any(answer => answer.QuestionId == Guid.Empty))
            errors.Add(new ResultError(ResultErrorType.Validation, "Question identifier is required."));
        return errors;
    }
}

public sealed class SubmitPositionApplicationHandler
    : IRequestHandler<SubmitPositionApplicationCommand, Result<Guid>>
{
    private readonly IPositionRepository _positions;
    private readonly IPositionApplicationRepository _applications;
    private readonly IRecruitmentLookupRepository _lookups;

    public SubmitPositionApplicationHandler(
        IPositionRepository positions,
        IPositionApplicationRepository applications,
        IRecruitmentLookupRepository lookups)
    {
        _positions = positions;
        _applications = applications;
        _lookups = lookups;
    }

    public async Task<Result<Guid>> Handle(
        SubmitPositionApplicationCommand request,
        CancellationToken cancellationToken)
    {
        var position = await _positions.GetByIdReadOnlyAsync(request.PositionId, cancellationToken);
        if (position is null)
            return Result.NotFound<Guid>("Position not found.");

        var questions = await _positions.GetQuestionsAsync(position.Id, cancellationToken);
        var questionsById = questions.ToDictionary(question => question.Id);
        var answersByQuestion = new Dictionary<Guid, string>();
        foreach (var answer in request.Answers)
        {
            if (!questionsById.ContainsKey(answer.QuestionId))
            {
                return Result.Failure<Guid>(new ResultError(
                    ResultErrorType.Validation,
                    $"Question '{answer.QuestionId}' does not belong to this position."));
            }

            if (!answersByQuestion.TryAdd(answer.QuestionId, answer.AnswerText ?? string.Empty))
            {
                return Result.Failure<Guid>(new ResultError(
                    ResultErrorType.Validation,
                    "Each question can only be answered once."));
            }
        }

        foreach (var question in questions.Where(question => question.IsRequired))
        {
            if (!answersByQuestion.TryGetValue(question.Id, out var answerText)
                || string.IsNullOrWhiteSpace(answerText))
            {
                return Result.Failure<Guid>(new ResultError(
                    ResultErrorType.Validation,
                    $"An answer is required for question '{question.Prompt}'."));
            }
        }

        var status = await _lookups.GetPositionApplicationStatusAsync(
            ApplicationStatusCatalog.Submitted,
            cancellationToken)
            ?? throw new InvalidOperationException(
                $"Application status '{ApplicationStatusCatalog.Submitted}' is not configured.");
        var application = new PositionApplication(
            position.Id,
            request.CandidateName,
            request.Email,
            request.Phone,
            request.CvFileName,
            request.CvText,
            status);
        foreach (var question in questions.OrderBy(question => question.DisplayOrder))
        {
            if (!answersByQuestion.TryGetValue(question.Id, out var answerText)
                || string.IsNullOrWhiteSpace(answerText))
            {
                continue;
            }

            application.AddAnswer(question, answerText);
        }

        await _applications.AddAsync(application, cancellationToken);
        return Result.Success(application.Id);
    }
}
