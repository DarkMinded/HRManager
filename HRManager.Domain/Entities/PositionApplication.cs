using System.Diagnostics.CodeAnalysis;

namespace HRManager.Domain.Entities;

public class PositionApplication : Entity
{
    [ExcludeFromCodeCoverage]
    private PositionApplication()
    {
    }

    public PositionApplication(
        Guid positionId,
        string candidateName,
        string email,
        string? phone,
        string? cvFileName,
        string? cvText,
        PositionApplicationStatus status)
    {
        if (positionId == Guid.Empty)
            throw new ArgumentException("Position identifier is required.", nameof(positionId));

        ArgumentNullException.ThrowIfNull(status);
        ChangeCandidateName(candidateName);
        ChangeEmail(email);
        ChangePhone(phone);
        ChangeCvFileName(cvFileName);
        ChangeCvText(cvText);
        PositionId = positionId;
        Status = status;
        StatusId = status.Id;
    }

    public Guid PositionId { get; private set; }
    public string CandidateName { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public string Phone { get; private set; } = string.Empty;
    public string? CvFileName { get; private set; }
    public string? CvText { get; private set; }
    public PositionApplicationStatus Status { get; private set; } = null!;
    public Guid StatusId { get; private set; }
    public ICollection<PositionApplicationAnswer> Answers { get; private set; } = [];

    public void ChangeCandidateName(string candidateName)
    {
        if (string.IsNullOrWhiteSpace(candidateName))
            throw new ArgumentException("Candidate name is required.", nameof(candidateName));

        CandidateName = candidateName.Trim();
    }

    public void ChangeEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
            throw new ArgumentException("Candidate email is required.", nameof(email));

        Email = email.Trim();
    }

    public void ChangePhone(string? phone) => Phone = phone?.Trim() ?? string.Empty;

    public void ChangeCvFileName(string? cvFileName) =>
        CvFileName = string.IsNullOrWhiteSpace(cvFileName) ? null : cvFileName.Trim();

    public void ChangeCvText(string? cvText) =>
        CvText = string.IsNullOrWhiteSpace(cvText) ? null : cvText.Trim();

    public void ChangeStatus(PositionApplicationStatus status)
    {
        ArgumentNullException.ThrowIfNull(status);
        Status = status;
        StatusId = status.Id;
    }

    public PositionApplicationAnswer AddAnswer(PositionQuestion question, string answerText)
    {
        ArgumentNullException.ThrowIfNull(question);
        if (question.PositionId != PositionId)
            throw new ArgumentException("Question does not belong to the position.", nameof(question));

        var answer = new PositionApplicationAnswer(this, question, answerText);
        Answers.Add(answer);
        return answer;
    }
}
