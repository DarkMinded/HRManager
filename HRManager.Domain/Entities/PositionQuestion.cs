using System.Diagnostics.CodeAnalysis;

namespace HRManager.Domain.Entities;

public class PositionQuestion : Entity
{
    [ExcludeFromCodeCoverage]
    private PositionQuestion()
    {
    }

    public PositionQuestion(Guid positionId, string prompt, int displayOrder, bool isRequired)
    {
        if (positionId == Guid.Empty)
            throw new ArgumentException("Position identifier is required.", nameof(positionId));

        PositionId = positionId;
        ChangePrompt(prompt);
        ChangeDisplayOrder(displayOrder);
        IsRequired = isRequired;
    }

    public Guid PositionId { get; private set; }
    public string Prompt { get; private set; } = string.Empty;
    public int DisplayOrder { get; private set; }
    public bool IsRequired { get; private set; }

    public void ChangePrompt(string prompt)
    {
        if (string.IsNullOrWhiteSpace(prompt))
            throw new ArgumentException("Question prompt is required.", nameof(prompt));

        Prompt = prompt.Trim();
    }

    public void ChangeDisplayOrder(int displayOrder)
    {
        if (displayOrder < 0)
            throw new ArgumentOutOfRangeException(nameof(displayOrder), "Question order cannot be negative.");

        DisplayOrder = displayOrder;
    }

    public void ChangeRequired(bool isRequired) => IsRequired = isRequired;
}
