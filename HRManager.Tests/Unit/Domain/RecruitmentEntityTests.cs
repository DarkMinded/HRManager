using HRManager.Domain.Entities;

namespace HRManager.Tests.Unit.Domain;

[Trait("Category", "Unit")]
public class RecruitmentEntityTests
{
    private static readonly DateTime UtcNow = new(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc);

    [Fact]
    public void JobRequestStatusValidatesAndNormalizesName()
    {
        var status = new JobRequestStatus(" Submitted ");
        Assert.Equal("Submitted", status.Name);
        Assert.Throws<ArgumentException>(() => new JobRequestStatus(" "));
        Assert.Throws<ArgumentException>(() => status.ChangeName(""));

        status.ChangeName(" Approved ");
        Assert.Equal("Approved", status.Name);
    }

    [Fact]
    public void JobRequestValidatesFieldsAndReview()
    {
        var status = new JobRequestStatus("Submitted");
        var requesterId = Guid.NewGuid();
        var request = new JobRequest(
            requesterId,
            " Developer ",
            " Build software ",
            " Team growth ",
            status);

        Assert.Equal(requesterId, request.RequestedById);
        Assert.Equal("Developer", request.Title);
        Assert.Equal("Build software", request.Description);
        Assert.Equal("Team growth", request.Justification);
        Assert.Same(status, request.Status);
        Assert.Equal(status.Id, request.StatusId);
        Assert.Null(request.ReviewedById);
        Assert.Null(request.ReviewedAtUtc);

        Assert.Throws<ArgumentException>(() =>
            new JobRequest(Guid.Empty, "Title", "Description", "Justification", status));
        Assert.Throws<ArgumentNullException>(() =>
            new JobRequest(requesterId, "Title", "Description", "Justification", null!));
        Assert.Throws<ArgumentException>(() =>
            new JobRequest(requesterId, " ", "Description", "Justification", status));
        Assert.Throws<ArgumentException>(() =>
            new JobRequest(requesterId, "Title", " ", "Justification", status));
        Assert.Throws<ArgumentException>(() =>
            new JobRequest(requesterId, "Title", "Description", " ", status));

        Assert.Throws<ArgumentException>(() => request.ChangeTitle(" "));
        Assert.Throws<ArgumentException>(() => request.ChangeDescription(" "));
        Assert.Throws<ArgumentException>(() => request.ChangeJustification(" "));
        request.ChangeTitle(" Senior Developer ");
        request.ChangeDescription(" Build and review software ");
        request.ChangeJustification(" Product expansion ");
        Assert.Equal("Senior Developer", request.Title);
        Assert.Equal("Build and review software", request.Description);
        Assert.Equal("Product expansion", request.Justification);

        var approved = new JobRequestStatus("Approved");
        var reviewerId = Guid.NewGuid();
        Assert.Throws<ArgumentNullException>(() => request.ChangeStatus(null!, reviewerId, UtcNow));
        Assert.Throws<ArgumentException>(() => request.ChangeStatus(approved, Guid.Empty, UtcNow));
        var localReviewedAt = UtcNow.ToLocalTime();
        request.ChangeStatus(approved, reviewerId, localReviewedAt);
        Assert.Same(approved, request.Status);
        Assert.Equal(approved.Id, request.StatusId);
        Assert.Equal(reviewerId, request.ReviewedById);
        Assert.Equal(UtcNow, request.ReviewedAtUtc);
        Assert.Equal(DateTimeKind.Utc, request.ReviewedAtUtc!.Value.Kind);
    }

    [Fact]
    public void PositionApplicationStatusValidatesAndNormalizesName()
    {
        var status = new PositionApplicationStatus(" Submitted ");
        Assert.Equal("Submitted", status.Name);
        Assert.Throws<ArgumentException>(() => new PositionApplicationStatus(" "));
        Assert.Throws<ArgumentException>(() => status.ChangeName(" "));
        status.ChangeName(" Reviewed ");
        Assert.Equal("Reviewed", status.Name);
    }

    [Fact]
    public void PositionQuestionValidatesAndChanges()
    {
        var positionId = Guid.NewGuid();
        var question = new PositionQuestion(positionId, " Why apply? ", 2, true);

        Assert.Equal(positionId, question.PositionId);
        Assert.Equal("Why apply?", question.Prompt);
        Assert.Equal(2, question.DisplayOrder);
        Assert.True(question.IsRequired);

        Assert.Throws<ArgumentException>(() => new PositionQuestion(Guid.Empty, "Question", 0, true));
        Assert.Throws<ArgumentException>(() => new PositionQuestion(positionId, " ", 0, true));
        Assert.Throws<ArgumentOutOfRangeException>(() => new PositionQuestion(positionId, "Question", -1, true));
        Assert.Throws<ArgumentException>(() => question.ChangePrompt(" "));
        Assert.Throws<ArgumentOutOfRangeException>(() => question.ChangeDisplayOrder(-1));

        question.ChangePrompt(" Tell us about yourself ");
        question.ChangeDisplayOrder(5);
        question.ChangeRequired(false);
        Assert.Equal("Tell us about yourself", question.Prompt);
        Assert.Equal(5, question.DisplayOrder);
        Assert.False(question.IsRequired);
    }

    [Fact]
    public void PositionApplicationValidatesFieldsAndManagesAnswers()
    {
        var positionId = Guid.NewGuid();
        var status = new PositionApplicationStatus("Submitted");
        var application = new PositionApplication(
            positionId,
            " Jane Doe ",
            " jane@example.com ",
            " +351 912 345 678 ",
            " jane.pdf ",
            " Jane CV ",
            status);

        Assert.Equal(positionId, application.PositionId);
        Assert.Equal("Jane Doe", application.CandidateName);
        Assert.Equal("jane@example.com", application.Email);
        Assert.Equal("+351 912 345 678", application.Phone);
        Assert.Equal("jane.pdf", application.CvFileName);
        Assert.Equal("Jane CV", application.CvText);
        Assert.Same(status, application.Status);
        Assert.Equal(status.Id, application.StatusId);

        Assert.Throws<ArgumentException>(() =>
            new PositionApplication(Guid.Empty, "Jane", "jane@example.com", null, null, null, status));
        Assert.Throws<ArgumentNullException>(() =>
            new PositionApplication(positionId, "Jane", "jane@example.com", null, null, null, null!));
        Assert.Throws<ArgumentException>(() =>
            new PositionApplication(positionId, " ", "jane@example.com", null, null, null, status));
        Assert.Throws<ArgumentException>(() =>
            new PositionApplication(positionId, "Jane", " ", null, null, null, status));

        Assert.Throws<ArgumentException>(() => application.ChangeCandidateName(" "));
        Assert.Throws<ArgumentException>(() => application.ChangeEmail(""));
        Assert.Throws<ArgumentNullException>(() => application.ChangeStatus(null!));
        application.ChangeCandidateName(" Jane Smith ");
        application.ChangeEmail(" jane.smith@example.com ");
        application.ChangePhone(null);
        application.ChangePhone(" 123 ");
        application.ChangePhone(" ");
        application.ChangeCvFileName(null);
        application.ChangeCvFileName(" new.pdf ");
        application.ChangeCvFileName(" ");
        application.ChangeCvText(null);
        application.ChangeCvText(" new text ");
        application.ChangeCvText(" ");

        var reviewed = new PositionApplicationStatus("Reviewed");
        application.ChangeStatus(reviewed);
        Assert.Same(reviewed, application.Status);
        Assert.Equal(reviewed.Id, application.StatusId);

        var question = new PositionQuestion(positionId, " Why apply? ", 0, true);
        var answer = application.AddAnswer(question, " I love the role ");
        Assert.Single(application.Answers);
        Assert.Same(application, answer.PositionApplication);
        Assert.Equal(application.Id, answer.PositionApplicationId);
        Assert.Equal(question.Id, answer.PositionQuestionId);
        Assert.Equal("Why apply?", answer.QuestionPrompt);
        Assert.Equal("I love the role", answer.AnswerText);

        var foreignQuestion = new PositionQuestion(Guid.NewGuid(), "Other", 0, false);
        Assert.Throws<ArgumentException>(() => application.AddAnswer(foreignQuestion, "Answer"));
        Assert.Throws<ArgumentException>(() => new PositionApplicationAnswer(application, foreignQuestion, "Answer"));
        Assert.Throws<ArgumentNullException>(() => application.AddAnswer(null!, "Answer"));
        Assert.Throws<ArgumentException>(() => application.AddAnswer(question, " "));
    }
}
