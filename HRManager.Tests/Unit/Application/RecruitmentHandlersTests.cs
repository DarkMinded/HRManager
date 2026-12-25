using System.IO.Compression;
using System.Text;
using HRManager.Application.Common;
using HRManager.Application.JobRequests;
using HRManager.Application.Positions;
using HRManager.Application.Recruitment;
using HRManager.Application.Security;
using HRManager.Domain.Entities;
using HRManager.Tests.Support;

namespace HRManager.Tests.Unit.Application;

[Trait("Category", "Unit")]
public class RecruitmentHandlersTests
{
    [Fact]
    public void CvParserParsesPlainTextAndNormalizesFields()
    {
        var parser = new CvParser();
        var content = Encoding.UTF8.GetBytes(
            "Curriculum Vitae\r\nName: Jane Doe\r\njane@example.com\r\n+351 912 345 678\r\nhttps://example.com\r\nDeveloper");

        var result = parser.Parse(" jane.txt ", content);

        Assert.True(result.IsSuccess);
        Assert.Equal("Jane Doe", result.Value!.CandidateName);
        Assert.Equal("jane@example.com", result.Value.Email);
        Assert.Equal("+351 912 345 678", result.Value.Phone);
        Assert.Contains("Developer", result.Value.CvText);

        var minimal = parser.Parse("cv.md", Encoding.UTF8.GetBytes("Jane Doe\n\nNo contact details\n1-----2\n1234567890123456"));
        Assert.True(minimal.IsSuccess);
        Assert.Equal("Jane Doe", minimal.Value!.CandidateName);
        Assert.Equal(string.Empty, minimal.Value.Email);
        Assert.Equal(string.Empty, minimal.Value.Phone);

        var headingOnly = parser.Parse("cv.csv", Encoding.UTF8.GetBytes(
            "Resume\nthis line is intentionally much longer than one hundred characters to be ignored by the cv parser because it cannot reasonably be a candidate name\n!!\n123456789\nhttps://example.com\nmail@example.com\nCV"));
        Assert.True(headingOnly.IsSuccess);
        Assert.Equal(string.Empty, headingOnly.Value!.CandidateName);

        var longText = parser.Parse("long.txt", Encoding.UTF8.GetBytes(new string('a', 21_000)));
        Assert.True(longText.IsSuccess);
        Assert.Equal(20_000, longText.Value!.CvText.Length);
    }

    [Fact]
    public void CvParserValidatesFilesAndUnsupportedFormats()
    {
        var parser = new CvParser();

        var missing = parser.Parse(" ", []);
        Assert.False(missing.IsSuccess);
        Assert.Equal(
            ["CV file name is required.", "CV file is required."],
            missing.Errors.Select(error => error.Message));

        var tooLarge = parser.Parse("huge.pdf", new byte[5 * 1024 * 1024 + 1]);
        Assert.Equal("CV file must be 5 MB or smaller.", Assert.Single(tooLarge.Errors).Message);

        var unsupported = parser.Parse("cv.exe", [1, 2, 3]);
        Assert.Equal(
            "Unsupported CV file type. Use PDF, DOCX, TXT, MD, or CSV.",
            Assert.Single(unsupported.Errors).Message);

        var emptyText = parser.Parse("empty.txt", Encoding.UTF8.GetBytes(" \r\n "));
        Assert.Equal("Could not extract text from the CV file.", Assert.Single(emptyText.Errors).Message);
    }

    [Fact]
    public void CvParserExtractsDocxAndRejectsInvalidDocx()
    {
        var parser = new CvParser();
        var docx = CreateDocx(["Jane Doe", "jane@example.com", "+351 912 345 678"]);
        var result = parser.Parse("jane.docx", docx);
        Assert.True(result.IsSuccess);
        Assert.Equal("Jane Doe", result.Value!.CandidateName);
        Assert.Equal("jane@example.com", result.Value.Email);

        var invalidZip = parser.Parse("broken.docx", Encoding.UTF8.GetBytes("not a zip"));
        Assert.Equal("Could not extract text from the CV file.", Assert.Single(invalidZip.Errors).Message);

        using var missingEntryStream = new MemoryStream();
        using (var archive = new ZipArchive(missingEntryStream, ZipArchiveMode.Create, leaveOpen: true))
            archive.CreateEntry("other.xml");
        var missingEntry = parser.Parse("missing.docx", missingEntryStream.ToArray());
        Assert.Equal("Could not extract text from the CV file.", Assert.Single(missingEntry.Errors).Message);

        using var invalidXmlStream = new MemoryStream();
        using (var archive = new ZipArchive(invalidXmlStream, ZipArchiveMode.Create, leaveOpen: true))
        {
            using var writer = new StreamWriter(archive.CreateEntry("word/document.xml").Open());
            writer.Write("<w:document><broken>");
        }

        var invalidXml = parser.Parse("invalid.docx", invalidXmlStream.ToArray());
        Assert.Equal("Could not extract text from the CV file.", Assert.Single(invalidXml.Errors).Message);
    }

    [Fact]
    public void CvParserExtractsPdfTextAndEscapes()
    {
        var parser = new CvParser();
        var plainPdf = Encoding.Latin1.GetBytes(
            "%PDF-1.4\n1 0 obj\nstream\nBT\n(Jane Doe) Tj\n(jane@example.com) Tj\n(+351 912 345 678) Tj\nET\nendstream\n%%EOF");
        var plain = parser.Parse("jane.pdf", plainPdf);
        Assert.True(plain.IsSuccess);
        Assert.Equal("Jane Doe", plain.Value!.CandidateName);
        Assert.Equal("jane@example.com", plain.Value.Email);
        Assert.Equal("+351 912 345 678", plain.Value.Phone);

        using var compressed = new MemoryStream();
        using (var zlib = new ZLibStream(compressed, CompressionLevel.SmallestSize, leaveOpen: true))
        {
            var body = Encoding.Latin1.GetBytes(
                "BT\n(Name: Jane \\(Doe\\)) Tj\n(jane@example.com) Tj\nET");
            zlib.Write(body);
        }

        var compressedPdf = Encoding.Latin1.GetBytes(
            "%PDF-1.4\n1 0 obj\nstream\n" + Encoding.Latin1.GetString(compressed.ToArray()) + "\nendstream\n%%EOF");
        var parsedCompressed = parser.Parse("compressed.pdf", compressedPdf);
        Assert.True(parsedCompressed.IsSuccess);
        Assert.Equal("Jane (Doe)", parsedCompressed.Value!.CandidateName);
        Assert.Contains("jane@example.com", parsedCompressed.Value.CvText);

        var escapedPdf = Encoding.Latin1.GetBytes(
            "%PDF-1.4\n1 0 obj\nstream\nBT\n(A\\nB\\rC\\tD\\(E\\)F\\\\G\\qH) Tj ET\nendstream\n%%EOF");
        var escaped = parser.Parse("escaped.pdf", escapedPdf);
        Assert.True(escaped.IsSuccess);
        Assert.Contains("A\nB\nC\tD(E)F\\GqH", escaped.Value!.CvText);

        var brokenPdf = Encoding.Latin1.GetBytes("%PDF-1.4\n1 0 obj\nstream\nnot-compressed\nendstream\n%%EOF");
        var broken = parser.Parse("broken.pdf", brokenPdf);
        Assert.Equal("Could not extract text from the CV file.", Assert.Single(broken.Errors).Message);
    }

    [Fact]
    public async Task ExtractCvDataRequiresPermissionAndValidates()
    {
        using var host = new TestApplicationHost();
        host.Authorize(PermissionCatalog.ApplicationsWrite);

        var parsed = await host.Mediator.Send(
            new ExtractCvDataQuery
            {
                FileName = "jane.txt",
                Content = Encoding.UTF8.GetBytes("Jane Doe\njane@example.com")
            },
            TestContext.Current.CancellationToken);
        Assert.True(parsed.IsSuccess);
        Assert.Equal("Jane Doe", parsed.Value!.CandidateName);

        var invalid = await host.Mediator.Send(
            new ExtractCvDataQuery(),
            TestContext.Current.CancellationToken);
        Assert.Equal(
            ["CV file name is required.", "CV file is required."],
            invalid.Errors.Select(error => error.Message));

        host.Authorize();
        var forbidden = await host.Mediator.Send(
            new ExtractCvDataQuery { FileName = "a.txt", Content = [1] },
            TestContext.Current.CancellationToken);
        Assert.True(forbidden.IsForbidden);
    }

    [Fact]
    public async Task PositionQuestionsLoadUpdateValidateAndAudit()
    {
        using var host = new TestApplicationHost();
        host.Authorize(PermissionCatalog.PositionsRead, PermissionCatalog.PositionsWrite);
        var position = new Position("Developer", "Builds software");
        host.Positions.Items.Add(position);

        var empty = await host.Mediator.Send(
            new GetPositionQuestionsQuery { PositionId = position.Id },
            TestContext.Current.CancellationToken);
        Assert.True(empty.IsSuccess);
        Assert.Empty(empty.Value!);

        var saved = await host.Mediator.Send(
            new SetPositionQuestionsCommand
            {
                PositionId = position.Id,
                Questions =
                [
                    new PositionQuestionInput { Prompt = " Why apply? ", IsRequired = true },
                    new PositionQuestionInput { Prompt = " Availability? ", IsRequired = false }
                ]
            },
            TestContext.Current.CancellationToken);
        Assert.True(saved.IsSuccess);
        var loaded = await host.Mediator.Send(
            new GetPositionQuestionsQuery { PositionId = position.Id },
            TestContext.Current.CancellationToken);
        Assert.Equal(["Why apply?", "Availability?"], loaded.Value!.Select(question => question.Prompt));
        Assert.Equal([0, 1], loaded.Value!.Select(question => question.DisplayOrder));
        Assert.Equal([true, false], loaded.Value!.Select(question => question.IsRequired));
        Assert.Equal("positions.questions.update", Assert.Single(host.Audit.Entries).Action);

        var oldQuestions = loaded.Value!;
        var replaced = await host.Mediator.Send(
            new SetPositionQuestionsCommand
            {
                PositionId = position.Id,
                Questions = [new PositionQuestionInput { Prompt = "New question", IsRequired = true }]
            },
            TestContext.Current.CancellationToken);
        Assert.True(replaced.IsSuccess);
        var afterReplace = await host.Mediator.Send(
            new GetPositionQuestionsQuery { PositionId = position.Id },
            TestContext.Current.CancellationToken);
        Assert.Equal("New question", Assert.Single(afterReplace.Value!).Prompt);
        Assert.All(
            host.Positions.Questions.Where(question => oldQuestions.Select(old => old.Id).Contains(question.Id)),
            question => Assert.True(question.IsDeleted));

        var invalidSet = await host.Mediator.Send(
            new SetPositionQuestionsCommand
            {
                PositionId = Guid.Empty,
                Questions =
                [
                    new PositionQuestionInput { Prompt = " " },
                    new PositionQuestionInput { Prompt = "Dup" },
                    new PositionQuestionInput { Prompt = "dup" }
                ]
            },
            TestContext.Current.CancellationToken);
        Assert.Equal(
            [
                "Position identifier is required.",
                "Question prompt is required.",
                "Question prompts must be unique."
            ],
            invalidSet.Errors.Select(error => error.Message));

        var missingSet = await host.Mediator.Send(
            new SetPositionQuestionsCommand { PositionId = Guid.NewGuid() },
            TestContext.Current.CancellationToken);
        Assert.Equal(ResultErrorType.NotFound, Assert.Single(missingSet.Errors).Type);

        var missingGet = await host.Mediator.Send(
            new GetPositionQuestionsQuery { PositionId = Guid.NewGuid() },
            TestContext.Current.CancellationToken);
        Assert.Equal(ResultErrorType.NotFound, Assert.Single(missingGet.Errors).Type);

        var invalidGet = await host.Mediator.Send(
            new GetPositionQuestionsQuery { PositionId = Guid.Empty },
            TestContext.Current.CancellationToken);
        Assert.Equal(ResultErrorType.Validation, Assert.Single(invalidGet.Errors).Type);

        host.Authorize();
        var forbidden = await host.Mediator.Send(
            new GetPositionQuestionsQuery { PositionId = position.Id },
            TestContext.Current.CancellationToken);
        Assert.True(forbidden.IsForbidden);
    }

    [Fact]
    public async Task PositionApplicationFormReturnsPositionAndQuestions()
    {
        using var host = new TestApplicationHost();
        host.Authorize(PermissionCatalog.ApplicationsWrite);
        var position = new Position("Developer", "Builds software");
        host.Positions.Items.Add(position);
        host.Positions.Questions.Add(new PositionQuestion(position.Id, "Why apply?", 1, true));
        host.Positions.Questions.Add(new PositionQuestion(position.Id, "Availability?", 0, false));

        var result = await host.Mediator.Send(
            new GetPositionApplicationFormQuery { PositionId = position.Id },
            TestContext.Current.CancellationToken);
        Assert.True(result.IsSuccess);
        Assert.Equal(position.Id, result.Value!.PositionId);
        Assert.Equal("Developer", result.Value.PositionName);
        Assert.Equal("Builds software", result.Value.Description);
        Assert.Equal(["Availability?", "Why apply?"], result.Value.Questions.Select(question => question.Prompt));

        var missing = await host.Mediator.Send(
            new GetPositionApplicationFormQuery { PositionId = Guid.NewGuid() },
            TestContext.Current.CancellationToken);
        Assert.Equal(ResultErrorType.NotFound, Assert.Single(missing.Errors).Type);

        var invalid = await host.Mediator.Send(
            new GetPositionApplicationFormQuery { PositionId = Guid.Empty },
            TestContext.Current.CancellationToken);
        Assert.Equal(ResultErrorType.Validation, Assert.Single(invalid.Errors).Type);
    }

    [Fact]
    public async Task SubmitPositionApplicationValidatesAnswersPersistsAndAudits()
    {
        using var host = new TestApplicationHost();
        var userId = host.Authorize(PermissionCatalog.ApplicationsWrite);
        var position = new Position("Developer", "Builds software");
        host.Positions.Items.Add(position);
        var required = new PositionQuestion(position.Id, "Why apply?", 0, true);
        var optional = new PositionQuestion(position.Id, "Availability?", 1, false);
        host.Positions.Questions.AddRange([required, optional]);

        var submitted = await host.Mediator.Send(
            new SubmitPositionApplicationCommand
            {
                PositionId = position.Id,
                CandidateName = " Jane Doe ",
                Email = " jane@example.com ",
                Phone = " +351 912 345 678 ",
                CvFileName = "jane.pdf",
                CvText = "Jane CV",
                Answers =
                [
                    new PositionApplicationAnswerInput { QuestionId = required.Id, AnswerText = " Great role " },
                    new PositionApplicationAnswerInput { QuestionId = optional.Id, AnswerText = " " }
                ]
            },
            TestContext.Current.CancellationToken);
        Assert.True(submitted.IsSuccess);
        var application = Assert.Single(host.Applications.Items);
        Assert.Equal(submitted.Value, application.Id);
        Assert.Equal("Jane Doe", application.CandidateName);
        Assert.Equal("jane@example.com", application.Email);
        Assert.Equal(ApplicationStatusCatalog.Submitted, application.Status.Name);
        var answer = Assert.Single(application.Answers);
        Assert.Equal("Why apply?", answer.QuestionPrompt);
        Assert.Equal("Great role", answer.AnswerText);
        var audit = Assert.Single(host.Audit.Entries);
        Assert.Equal("applications.submit", audit.Action);
        Assert.Equal("PositionApplication", audit.EntityType);
        Assert.Equal(AuditOutcomeCatalog.Success, audit.Outcome);
        Assert.Equal(userId, host.CurrentUser.UserId);

        var minimalSubmitted = await host.Mediator.Send(
            new SubmitPositionApplicationCommand
            {
                PositionId = position.Id,
                CandidateName = "John Doe",
                Email = "john@example.com",
                Answers =
                [
                    new PositionApplicationAnswerInput { QuestionId = optional.Id, AnswerText = null! },
                    new PositionApplicationAnswerInput { QuestionId = required.Id, AnswerText = "Answer" }
                ]
            },
            TestContext.Current.CancellationToken);
        Assert.True(minimalSubmitted.IsSuccess);
        Assert.Equal(2, host.Applications.Items.Count);
        Assert.Single(host.Applications.Items[^1].Answers);

        var requiredOnly = await host.Mediator.Send(
            new SubmitPositionApplicationCommand
            {
                PositionId = position.Id,
                CandidateName = "Mary Doe",
                Email = "mary@example.com",
                Answers = [new PositionApplicationAnswerInput { QuestionId = required.Id, AnswerText = "Answer" }]
            },
            TestContext.Current.CancellationToken);
        Assert.True(requiredOnly.IsSuccess);
        Assert.Equal(3, host.Applications.Items.Count);

        var invalid = await host.Mediator.Send(
            new SubmitPositionApplicationCommand
            {
                PositionId = Guid.Empty,
                CandidateName = " ",
                Email = "bad",
                Phone = new string('1', 51),
                Answers = [new PositionApplicationAnswerInput { QuestionId = Guid.Empty }]
            },
            TestContext.Current.CancellationToken);
        Assert.Equal(
            [
                "Position identifier is required.",
                "Candidate name is required.",
                "Candidate email is invalid.",
                "Candidate phone must be at most 50 characters.",
                "Question identifier is required."
            ],
            invalid.Errors.Select(error => error.Message));

        var missingEmail = await host.Mediator.Send(
            new SubmitPositionApplicationCommand { PositionId = position.Id, CandidateName = "Jane" },
            TestContext.Current.CancellationToken);
        Assert.Contains("Candidate email is required.", missingEmail.Errors.Select(error => error.Message));

        var missingPosition = await host.Mediator.Send(
            new SubmitPositionApplicationCommand
            {
                PositionId = Guid.NewGuid(),
                CandidateName = "Jane",
                Email = "jane@example.com"
            },
            TestContext.Current.CancellationToken);
        Assert.Equal(ResultErrorType.NotFound, Assert.Single(missingPosition.Errors).Type);

        var foreignQuestion = await host.Mediator.Send(
            new SubmitPositionApplicationCommand
            {
                PositionId = position.Id,
                CandidateName = "Jane",
                Email = "jane@example.com",
                Answers = [new PositionApplicationAnswerInput { QuestionId = Guid.NewGuid(), AnswerText = "Answer" }]
            },
            TestContext.Current.CancellationToken);
        Assert.Contains("does not belong to this position", Assert.Single(foreignQuestion.Errors).Message);

        var duplicateAnswer = await host.Mediator.Send(
            new SubmitPositionApplicationCommand
            {
                PositionId = position.Id,
                CandidateName = "Jane",
                Email = "jane@example.com",
                Answers =
                [
                    new PositionApplicationAnswerInput { QuestionId = required.Id, AnswerText = "One" },
                    new PositionApplicationAnswerInput { QuestionId = required.Id, AnswerText = "Two" }
                ]
            },
            TestContext.Current.CancellationToken);
        Assert.Equal("Each question can only be answered once.", Assert.Single(duplicateAnswer.Errors).Message);

        var missingRequired = await host.Mediator.Send(
            new SubmitPositionApplicationCommand
            {
                PositionId = position.Id,
                CandidateName = "Jane",
                Email = "jane@example.com"
            },
            TestContext.Current.CancellationToken);
        Assert.Equal(
            "An answer is required for question 'Why apply?'.",
            Assert.Single(missingRequired.Errors).Message);

        host.RecruitmentLookups.ApplicationStatuses.RemoveAll(
            status => status.Name == ApplicationStatusCatalog.Submitted);
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => host.Mediator.Send(
            new SubmitPositionApplicationCommand
            {
                PositionId = position.Id,
                CandidateName = "Jane",
                Email = "jane@example.com",
                Answers = [new PositionApplicationAnswerInput { QuestionId = required.Id, AnswerText = "Answer" }]
            },
            TestContext.Current.CancellationToken));
        Assert.Equal("Application status 'Submitted' is not configured.", exception.Message);
    }

    [Fact]
    public async Task GetAndReviewPositionApplicationsMapAndManageStatus()
    {
        using var host = new TestApplicationHost();
        host.Authorize(PermissionCatalog.ApplicationsRead, PermissionCatalog.ApplicationsExecute);
        var position = new Position("Developer", "Builds software");
        host.Positions.Items.Add(position);
        var question = new PositionQuestion(position.Id, "Why apply?", 0, true);
        host.Positions.Questions.Add(question);
        var submitted = host.RecruitmentLookups.ApplicationStatuses.Single(
            status => status.Name == ApplicationStatusCatalog.Submitted);
        var application = new PositionApplication(
            position.Id,
            "Jane Doe",
            "jane@example.com",
            "123",
            "jane.pdf",
            "Jane CV",
            submitted);
        application.MarkCreated(TestApplicationHost.UtcNow.UtcDateTime);
        application.AddAnswer(question, "Interested");
        host.Applications.Items.Add(application);

        var listed = await host.Mediator.Send(
            new GetPositionApplicationsQuery(),
            TestContext.Current.CancellationToken);
        Assert.True(listed.IsSuccess);
        var item = Assert.Single(listed.Value!);
        Assert.Equal("Developer", item.PositionName);
        Assert.Equal("Jane Doe", item.CandidateName);
        Assert.Equal("jane@example.com", item.Email);
        Assert.Equal("123", item.Phone);
        Assert.Equal("jane.pdf", item.CvFileName);
        Assert.Equal("Jane CV", item.CvText);
        Assert.Equal(ApplicationStatusCatalog.Submitted, item.Status);
        Assert.Equal(TestApplicationHost.UtcNow.UtcDateTime, item.SubmittedAtUtc);
        var answer = Assert.Single(item.Answers);
        Assert.Equal(question.Id, answer.QuestionId);
        Assert.Equal("Why apply?", answer.QuestionPrompt);
        Assert.Equal("Interested", answer.AnswerText);
        Assert.Equal(application.Id, item.Id);
        Assert.Equal(position.Id, item.PositionId);

        var invalid = await host.Mediator.Send(
            new ReviewPositionApplicationCommand { Id = Guid.Empty, Decision = "Other" },
            TestContext.Current.CancellationToken);
        Assert.Equal(
            [
                "Application identifier is required.",
                "Decision must be 'Reviewed' or 'Rejected'."
            ],
            invalid.Errors.Select(error => error.Message));

        var missing = await host.Mediator.Send(
            new ReviewPositionApplicationCommand { Id = Guid.NewGuid(), Decision = ApplicationStatusCatalog.Reviewed },
            TestContext.Current.CancellationToken);
        Assert.Equal(ResultErrorType.NotFound, Assert.Single(missing.Errors).Type);

        var reviewed = await host.Mediator.Send(
            new ReviewPositionApplicationCommand
            {
                Id = application.Id,
                Decision = ApplicationStatusCatalog.Reviewed
            },
            TestContext.Current.CancellationToken);
        Assert.True(reviewed.IsSuccess);
        Assert.Equal(ApplicationStatusCatalog.Reviewed, application.Status.Name);
        Assert.Equal(1, host.Applications.UpdateCalls);
        Assert.Contains(
            host.Audit.Entries,
            audit => audit.Action == "applications.review" && audit.Outcome == AuditOutcomeCatalog.Success);

        var conflict = await host.Mediator.Send(
            new ReviewPositionApplicationCommand
            {
                Id = application.Id,
                Decision = ApplicationStatusCatalog.Rejected
            },
            TestContext.Current.CancellationToken);
        Assert.Equal(ResultErrorType.Conflict, Assert.Single(conflict.Errors).Type);

        var second = new PositionApplication(
            position.Id,
            "John Doe",
            "john@example.com",
            null,
            null,
            null,
            submitted);
        host.Applications.Items.Add(second);
        host.RecruitmentLookups.ApplicationStatuses.RemoveAll(
            status => status.Name == ApplicationStatusCatalog.Rejected);
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => host.Mediator.Send(
            new ReviewPositionApplicationCommand
            {
                Id = second.Id,
                Decision = ApplicationStatusCatalog.Rejected
            },
            TestContext.Current.CancellationToken));
        Assert.Equal("Application status 'Rejected' is not configured.", exception.Message);

        host.Authorize();
        var forbidden = await host.Mediator.Send(
            new GetPositionApplicationsQuery(),
            TestContext.Current.CancellationToken);
        Assert.True(forbidden.IsForbidden);
    }

    [Fact]
    public async Task JobRequestCreateListAndReviewWorkflow()
    {
        using var host = new TestApplicationHost();
        var managerId = host.Authorize(
            PermissionCatalog.JobRequestsRead,
            PermissionCatalog.JobRequestsWrite,
            PermissionCatalog.JobRequestsExecute);
        var submitted = host.RecruitmentLookups.JobRequestStatuses.Single(
            status => status.Name == JobRequestStatusCatalog.Submitted);

        var invalid = await host.Mediator.Send(
            new CreateJobRequestCommand { Title = " ", Description = "", Justification = " " },
            TestContext.Current.CancellationToken);
        Assert.Equal(
            [
                "Job request title is required.",
                "Job request description is required.",
                "Job request justification is required."
            ],
            invalid.Errors.Select(error => error.Message));

        var created = await host.Mediator.Send(
            new CreateJobRequestCommand
            {
                Title = " Developer ",
                Description = " Build software ",
                Justification = " Team growth "
            },
            TestContext.Current.CancellationToken);
        Assert.True(created.IsSuccess);
        var request = Assert.Single(host.JobRequests.Items);
        Assert.Equal(created.Value, request.Id);
        Assert.Equal(managerId, request.RequestedById);
        Assert.Equal("Developer", request.Title);
        Assert.Equal(JobRequestStatusCatalog.Submitted, request.Status.Name);
        var createAudit = Assert.Single(host.Audit.Entries);
        Assert.Equal("jobrequests.create", createAudit.Action);
        Assert.Equal("JobRequest", createAudit.EntityType);
        request.MarkCreated(TestApplicationHost.UtcNow.UtcDateTime);

        var listed = await host.Mediator.Send(
            new GetJobRequestsQuery(),
            TestContext.Current.CancellationToken);
        Assert.True(listed.IsSuccess);
        var item = Assert.Single(listed.Value!);
        Assert.Equal(request.Id, item.Id);
        Assert.Equal("Developer", item.Title);
        Assert.Equal("Build software", item.Description);
        Assert.Equal("Team growth", item.Justification);
        Assert.Equal(JobRequestStatusCatalog.Submitted, item.Status);
        Assert.Equal(managerId, item.RequestedById);
        Assert.Null(item.ReviewedById);
        Assert.Null(item.ReviewedAtUtc);
        Assert.Equal(TestApplicationHost.UtcNow.UtcDateTime, item.SubmittedAtUtc);

        var invalidApprove = await host.Mediator.Send(
            new ApproveJobRequestCommand { Id = Guid.Empty },
            TestContext.Current.CancellationToken);
        Assert.Equal("Job request identifier is required.", Assert.Single(invalidApprove.Errors).Message);
        var missingApprove = await host.Mediator.Send(
            new ApproveJobRequestCommand { Id = Guid.NewGuid() },
            TestContext.Current.CancellationToken);
        Assert.Equal(ResultErrorType.NotFound, Assert.Single(missingApprove.Errors).Type);

        var approved = await host.Mediator.Send(
            new ApproveJobRequestCommand { Id = request.Id },
            TestContext.Current.CancellationToken);
        Assert.True(approved.IsSuccess);
        Assert.Equal(JobRequestStatusCatalog.Approved, request.Status.Name);
        Assert.Equal(managerId, request.ReviewedById);
        Assert.Equal(TestApplicationHost.UtcNow.UtcDateTime, request.ReviewedAtUtc);
        var approvedList = await host.Mediator.Send(
            new GetJobRequestsQuery(),
            TestContext.Current.CancellationToken);
        var approvedItem = Assert.Single(approvedList.Value!, jobRequest => jobRequest.Id == request.Id);
        Assert.Equal(managerId, approvedItem.ReviewedById);
        Assert.Equal(TestApplicationHost.UtcNow.UtcDateTime, approvedItem.ReviewedAtUtc);
        Assert.Equal(1, host.JobRequests.UpdateCalls);
        Assert.Equal("jobrequests.approve", host.Audit.Entries[^1].Action);

        var conflict = await host.Mediator.Send(
            new RejectJobRequestCommand { Id = request.Id },
            TestContext.Current.CancellationToken);
        Assert.Equal(ResultErrorType.Conflict, Assert.Single(conflict.Errors).Type);

        var second = new JobRequest(
            managerId,
            "Designer",
            "Creates visuals",
            "Design team growth",
            submitted);
        host.JobRequests.Items.Add(second);
        var rejected = await host.Mediator.Send(
            new RejectJobRequestCommand { Id = second.Id },
            TestContext.Current.CancellationToken);
        Assert.True(rejected.IsSuccess);
        Assert.Equal(JobRequestStatusCatalog.Rejected, second.Status.Name);
        Assert.Equal("jobrequests.reject", host.Audit.Entries[^1].Action);

        var invalidReject = await host.Mediator.Send(
            new RejectJobRequestCommand { Id = Guid.Empty },
            TestContext.Current.CancellationToken);
        Assert.Equal("Job request identifier is required.", Assert.Single(invalidReject.Errors).Message);

        host.RecruitmentLookups.JobRequestStatuses.RemoveAll(
            status => status.Name == JobRequestStatusCatalog.Approved);
        var third = new JobRequest(managerId, "Tester", "Tests software", "Quality", submitted);
        host.JobRequests.Items.Add(third);
        var approveException = await Assert.ThrowsAsync<InvalidOperationException>(() => host.Mediator.Send(
            new ApproveJobRequestCommand { Id = third.Id },
            TestContext.Current.CancellationToken));
        Assert.Equal("Job request status 'Approved' is not configured.", approveException.Message);

        host.RecruitmentLookups.JobRequestStatuses.RemoveAll(
            status => status.Name == JobRequestStatusCatalog.Submitted);
        var createException = await Assert.ThrowsAsync<InvalidOperationException>(() => host.Mediator.Send(
            new CreateJobRequestCommand { Title = "T", Description = "D", Justification = "J" },
            TestContext.Current.CancellationToken));
        Assert.Equal("Job request status 'Submitted' is not configured.", createException.Message);

        host.Authorize();
        var forbiddenList = await host.Mediator.Send(
            new GetJobRequestsQuery(),
            TestContext.Current.CancellationToken);
        Assert.True(forbiddenList.IsForbidden);
        var forbiddenCreate = await host.Mediator.Send(
            new CreateJobRequestCommand { Title = "T", Description = "D", Justification = "J" },
            TestContext.Current.CancellationToken);
        Assert.True(forbiddenCreate.IsForbidden);
    }

    private static byte[] CreateDocx(IEnumerable<string> paragraphs)
    {
        using var stream = new MemoryStream();
        using (var archive = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            using var writer = new StreamWriter(archive.CreateEntry("word/document.xml").Open());
            writer.Write(
                "<w:document xmlns:w=\"http://schemas.openxmlformats.org/wordprocessingml/2006/main\"><w:body>"
                + string.Concat(paragraphs.Select(paragraph => $"<w:p><w:r><w:t>{paragraph}</w:t></w:r></w:p>"))
                + "</w:body></w:document>");
        }

        return stream.ToArray();
    }
}
