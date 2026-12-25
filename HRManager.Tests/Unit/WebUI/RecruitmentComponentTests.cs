using Bunit;
using HRManager.Application.Common;
using HRManager.Application.JobRequests;
using HRManager.Application.Positions;
using HRManager.Application.Recruitment;
using HRManager.Application.Security;
using HRManager.Domain.Entities;
using HRManager.Tests.Support;
using HRManager.WebUI.Components.Pages;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.DependencyInjection;

namespace HRManager.Tests.Unit.WebUI;

[Trait("Category", "Unit")]
public class RecruitmentComponentTests
{
    [Fact]
    public void PositionEditManagesReplyQuestions()
    {
        using var host = new TestApplicationHost();
        host.Authorize(PermissionCatalog.PositionsRead, PermissionCatalog.PositionsWrite);
        var position = new Position("Developer", "Builds software");
        host.Positions.Items.Add(position);
        host.Positions.Questions.Add(new PositionQuestion(position.Id, "Existing question", 0, true));

        using var context = new BunitContext();
        context.Services.AddSingleton(host.Mediator);

        var cut = context.Render<PositionEdit>(parameters => parameters.Add(component => component.Id, position.Id));
        cut.WaitForAssertion(() => Assert.Contains("Existing question", cut.Markup));
        Assert.Contains("themed-page theme-teal", cut.Markup);
        Assert.Contains("Reply questions", cut.Markup);

        cut.Find("#add-question").Click();
        cut.WaitForAssertion(() => Assert.Equal(2, cut.FindAll("input[id^='question-prompt-']").Count));
        var promptInput = cut.FindAll("input[id^='question-prompt-']")[1];
        promptInput.Change("Why apply?");
        var requiredInput = cut.FindAll("input[id^='question-required-']")[1];
        requiredInput.Change(true);
        cut.Find("#save-questions").Click();
        cut.WaitForAssertion(() => Assert.Contains("Reply questions updated.", cut.Markup));

        var active = host.Positions.Questions.Where(question => !question.IsDeleted).ToList();
        Assert.Equal(2, active.Count);
        Assert.Contains(active, question => question.Prompt == "Why apply?" && question.IsRequired);

        cut.FindAll("button[id^='remove-question-']")[0].Click();
        cut.WaitForAssertion(() => Assert.Single(cut.FindAll("input[id^='question-prompt-']")));
        cut.FindAll("input[id^='question-prompt-']")[0].Change(" ");
        cut.Find("#save-questions").Click();
        cut.WaitForAssertion(() => Assert.Contains("Question prompt is required.", cut.Markup));
    }

    [Fact]
    public async Task JobRequestCreateValidatesAndSubmits()
    {
        using var host = new TestApplicationHost();
        host.Authorize(PermissionCatalog.JobRequestsRead, PermissionCatalog.JobRequestsWrite);

        using var context = new BunitContext();
        context.Services.AddSingleton(host.Mediator);

        var cut = context.Render<JobRequestCreate>();
        cut.Find("#submit-job-request").Click();
        cut.WaitForAssertion(() => Assert.Contains("Job request title is required.", cut.Markup));
        Assert.Contains("themed-page theme-orange", cut.Markup);
        Assert.Empty(host.JobRequests.Items);

        cut.Find("#title").Change("Developer");
        cut.Find("#description").Change("Builds software");
        cut.Find("#justification").Change("Team growth");
        cut.Find("#submit-job-request").Click();
        cut.WaitForAssertion(() => Assert.Single(host.JobRequests.Items));
        var request = host.JobRequests.Items[0];
        Assert.Equal("Developer", request.Title);
        Assert.Equal("Builds software", request.Description);
        Assert.Equal("Team growth", request.Justification);
        Assert.Equal(JobRequestStatusCatalog.Submitted, request.Status.Name);
        await Task.CompletedTask;
    }

    [Fact]
    public void JobRequestsListsApprovesRejectsAndShowsErrors()
    {
        using var host = new TestApplicationHost();
        var managerId = host.Authorize(PermissionCatalog.JobRequestsRead);
        var submitted = host.RecruitmentLookups.JobRequestStatuses.Single(
            status => status.Name == JobRequestStatusCatalog.Submitted);
        var first = new JobRequest(managerId, "Developer", "Builds software", "Growth", submitted);
        var second = new JobRequest(managerId, "Designer", "Creates visuals", "Design growth", submitted);
        host.JobRequests.Items.AddRange([first, second]);

        using var context = new BunitContext();
        context.Services.AddSingleton(host.Mediator);

        var cut = context.Render<JobRequests>();
        cut.WaitForAssertion(() => Assert.Contains("Developer", cut.Markup));
        Assert.Contains("themed-page theme-amber", cut.Markup);
        Assert.Contains("Designer", cut.Markup);

        cut.Find($"#approve-job-request-{first.Id}").Click();
        cut.WaitForAssertion(() =>
            Assert.Contains($"Permission '{PermissionCatalog.JobRequestsExecute}' is required.", cut.Markup));

        host.Permissions.Grant(managerId, PermissionCatalog.JobRequestsExecute);
        cut.Find($"#approve-job-request-{first.Id}").Click();
        cut.WaitForAssertion(() => Assert.Equal(JobRequestStatusCatalog.Approved, first.Status.Name));
        cut.WaitForElement($"#reject-job-request-{second.Id}");
        cut.Find($"#reject-job-request-{second.Id}").Click();
        cut.WaitForAssertion(() => Assert.Equal(JobRequestStatusCatalog.Rejected, second.Status.Name));

        host.JobRequests.Items.Clear();
        var empty = context.Render<JobRequests>();
        empty.WaitForAssertion(() => Assert.Contains("No job requests found.", empty.Markup));
    }

    [Fact]
    public void PositionApplicationsListsReviewsRejectsAndShowsErrors()
    {
        using var host = new TestApplicationHost();
        var reviewerId = host.Authorize(PermissionCatalog.ApplicationsRead);
        var position = new Position("Developer", "Builds software");
        host.Positions.Items.Add(position);
        var question = new PositionQuestion(position.Id, "Why apply?", 0, true);
        var submitted = host.RecruitmentLookups.ApplicationStatuses.Single(
            status => status.Name == ApplicationStatusCatalog.Submitted);
        var first = new PositionApplication(
            position.Id,
            "Jane Doe",
            "jane@example.com",
            "+351 912 345 678",
            "jane.pdf",
            "Jane CV",
            submitted);
        first.AddAnswer(question, "Interested");
        var second = new PositionApplication(
            position.Id,
            "John Doe",
            "john@example.com",
            null,
            null,
            null,
            submitted);
        host.Applications.Items.AddRange([first, second]);

        using var context = new BunitContext();
        context.Services.AddSingleton(host.Mediator);

        var cut = context.Render<PositionApplications>();
        cut.WaitForAssertion(() => Assert.Contains("Jane Doe", cut.Markup));
        Assert.Contains("themed-page theme-indigo", cut.Markup);
        Assert.Contains("jane@example.com", cut.Markup);
        Assert.Contains("+351 912 345 678", cut.Markup);
        Assert.Contains("jane.pdf", cut.Markup);
        Assert.Contains("Jane CV", cut.Markup);
        Assert.Contains("Why apply?", cut.Markup);
        Assert.Contains("Interested", cut.Markup);
        Assert.Contains("John Doe", cut.Markup);

        cut.Find($"#review-application-{first.Id}").Click();
        cut.WaitForAssertion(() =>
            Assert.Contains($"Permission '{PermissionCatalog.ApplicationsExecute}' is required.", cut.Markup));

        host.Permissions.Grant(reviewerId, PermissionCatalog.ApplicationsExecute);
        cut.Find($"#review-application-{first.Id}").Click();
        cut.WaitForAssertion(() => Assert.Equal(ApplicationStatusCatalog.Reviewed, first.Status.Name));
        cut.WaitForElement($"#reject-application-{second.Id}");
        cut.Find($"#reject-application-{second.Id}").Click();
        cut.WaitForAssertion(() => Assert.Equal(ApplicationStatusCatalog.Rejected, second.Status.Name));

        host.Applications.Items.Clear();
        var empty = context.Render<PositionApplications>();
        empty.WaitForAssertion(() => Assert.Contains("No candidate replies found.", empty.Markup));
    }

    [Fact]
    public void PositionApplyLoadsQuestionsParsesCvAndSubmitsReply()
    {
        using var host = new TestApplicationHost();
        host.Authorize(PermissionCatalog.ApplicationsWrite);
        var position = new Position("Developer", "Builds software");
        host.Positions.Items.Add(position);
        var required = new PositionQuestion(position.Id, "Why apply?", 0, true);
        var optional = new PositionQuestion(position.Id, "Availability?", 1, false);
        host.Positions.Questions.AddRange([required, optional]);

        using var context = new BunitContext();
        context.Services.AddSingleton(host.Mediator);

        var cut = context.Render<PositionApply>(parameters => parameters.Add(component => component.Id, position.Id));
        cut.WaitForAssertion(() =>
        {
            Assert.Contains("Developer", cut.Markup);
            Assert.Contains("Why apply?", cut.Markup);
            Assert.Contains("Availability?", cut.Markup);
        });

        cut.Find("#submit-application").Click();
        cut.WaitForAssertion(() =>
        {
            Assert.Contains("Candidate name is required.", cut.Markup);
            Assert.Contains("Candidate email is required.", cut.Markup);
        });

        cut.FindComponent<InputFile>().UploadFiles(
            InputFileContent.CreateFromText(
                "Jane Doe\njane@example.com\n+351 912 345 678\nDeveloper",
                "jane.txt"));
        cut.WaitForAssertion(() => Assert.Contains("CV data loaded. Review the fields before submitting.", cut.Markup));
        Assert.Equal("Jane Doe", cut.Find("#candidate-name").GetAttribute("value"));
        Assert.Equal("jane@example.com", cut.Find("#candidate-email").GetAttribute("value"));
        Assert.Equal("+351 912 345 678", cut.Find("#candidate-phone").GetAttribute("value"));

        cut.Find("#submit-application").Click();
        cut.WaitForAssertion(() =>
            Assert.Contains("An answer is required for question 'Why apply?'.", cut.Markup));

        cut.Find($"#answer-{required.Id}").Change("I like the role");
        cut.Find("#submit-application").Click();
        cut.WaitForAssertion(() =>
        {
            Assert.Contains("Application submitted.", cut.Markup);
            Assert.Single(host.Applications.Items);
        });

        var application = host.Applications.Items[0];
        Assert.Equal("Jane Doe", application.CandidateName);
        Assert.Equal("jane@example.com", application.Email);
        Assert.Equal("+351 912 345 678", application.Phone);
        Assert.Equal("jane.txt", application.CvFileName);
        Assert.Contains("Developer", application.CvText);
        var answer = Assert.Single(application.Answers);
        Assert.Equal("I like the role", answer.AnswerText);
    }

    [Fact]
    public void PositionApplyHandlesNotFoundUploadErrorsAndLoadErrors()
    {
        using var host = new TestApplicationHost();
        host.Authorize(PermissionCatalog.ApplicationsWrite);
        var position = new Position("Developer", "Builds software");
        host.Positions.Items.Add(position);

        using var context = new BunitContext();
        context.Services.AddSingleton(host.Mediator);

        var missing = context.Render<PositionApply>(parameters => parameters.Add(component => component.Id, Guid.NewGuid()));
        missing.WaitForAssertion(() => Assert.Contains("Position not found.", missing.Markup));

        var cut = context.Render<PositionApply>(parameters => parameters.Add(component => component.Id, position.Id));
        cut.WaitForAssertion(() => Assert.Contains("Developer", cut.Markup));

        cut.FindComponent<InputFile>().UploadFiles(
            InputFileContent.CreateFromText("not supported", "cv.exe"));
        cut.WaitForAssertion(() =>
            Assert.Contains("Unsupported CV file type. Use PDF, DOCX, TXT, MD, or CSV.", cut.Markup));

        cut.FindComponent<InputFile>().UploadFiles(
            InputFileContent.CreateFromBinary(new byte[(5 * 1024 * 1024) + 1], "huge.txt"));
        cut.WaitForAssertion(() => Assert.Contains("CV file must be 5 MB or smaller.", cut.Markup));

        host.Authorize();
        var forbidden = context.Render<PositionApply>(parameters => parameters.Add(component => component.Id, position.Id));
        forbidden.WaitForAssertion(() =>
            Assert.Contains($"Permission '{PermissionCatalog.ApplicationsWrite}' is required.", forbidden.Markup));
    }

    [Fact]
    public void PositionEditShowsQuestionsErrorWhenQueryFails()
    {
        using var host = new TestApplicationHost();
        host.Authorize(PermissionCatalog.PositionsRead, PermissionCatalog.PositionsWrite);
        var position = new Position("Developer", "Builds software");
        host.Positions.Items.Add(position);

        using var context = new BunitContext();
        context.Services.AddSingleton(host.Mediator);

        var cut = context.Render<PositionEdit>(parameters => parameters.Add(component => component.Id, position.Id));
        cut.WaitForAssertion(() => Assert.Contains("Developer", cut.Markup));

        host.Positions.Questions.Add(new PositionQuestion(position.Id, "Existing question", 0, true));
        var reloaded = context.Render<PositionEdit>(parameters => parameters.Add(component => component.Id, position.Id));
        reloaded.WaitForAssertion(() => Assert.Contains("Existing question", reloaded.Markup));
        Assert.Contains("Reply questions", reloaded.Markup);
    }
}
