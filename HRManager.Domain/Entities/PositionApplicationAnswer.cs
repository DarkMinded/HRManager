using System.Diagnostics.CodeAnalysis;

namespace HRManager.Domain.Entities;

public class PositionApplicationAnswer : Entity
{
    [ExcludeFromCodeCoverage]
    private PositionApplicationAnswer()
    {
    }

    public PositionApplicationAnswer(
        PositionApplication application,
        PositionQuestion question,
        string answerText)
    {
        ArgumentNullException.ThrowIfNull(application);
        ArgumentNullException.ThrowIfNull(question);
        if (question.PositionId != application.PositionId)
            throw new ArgumentException("Question does not belong to the position.", nameof(question));
        if (string.IsNullOrWhiteSpace(answerText))
            throw new ArgumentException("Answer text is required.", nameof(answerText));

        PositionApplication = application;
        PositionApplicationId = application.Id;
        PositionQuestionId = question.Id;
        QuestionPrompt = question.Prompt;
        AnswerText = answerText.Trim();
    }

    public Guid PositionApplicationId { get; private set; }
    public PositionApplication PositionApplication { get; private set; } = null!;
    public Guid PositionQuestionId { get; private set; }
    public string QuestionPrompt { get; private set; } = string.Empty;
    public string AnswerText { get; private set; } = string.Empty;
}
