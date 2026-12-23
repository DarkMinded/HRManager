using HRManager.Application.Common;
using HRManager.Application.Security;
using MediatR;
using HRManager.Tests.Support;

namespace HRManager.Tests.Unit.Application;

[Trait("Category", "Unit")]
public class ResultAndBehaviorTests
{
    [Fact]
    public void ResultFactoriesSetSuccessAndErrorTypes()
    {
        Assert.True(Result.Success().IsSuccess);
        Assert.False(Result.Success().IsForbidden);

        var failure = Result.Failure(new ResultError(ResultErrorType.Conflict, "Conflict."));
        Assert.False(failure.IsSuccess);
        Assert.Equal(ResultErrorType.Conflict, Assert.Single(failure.Errors).Type);

        var validation = Result.ValidationFailure(["A", "B"]);
        Assert.Equal([ResultErrorType.Validation, ResultErrorType.Validation], validation.Errors.Select(error => error.Type));

        Assert.True(Result.Forbidden("Forbidden.").IsForbidden);
        Assert.Equal(ResultErrorType.Unauthorized, Assert.Single(Result.Unauthorized("Unauthorized.").Errors).Type);
        Assert.Equal(ResultErrorType.NotFound, Assert.Single(Result.NotFound("Missing.").Errors).Type);

        var typed = Result.Success(42);
        Assert.True(typed.IsSuccess);
        Assert.Equal(42, typed.Value);

        var typedFailure = Result.Failure<int>(new ResultError(ResultErrorType.Failure, "Failed."));
        Assert.False(typedFailure.IsSuccess);
        Assert.Equal(0, typedFailure.Value);
        Assert.Equal("Failed.", Assert.Single(typedFailure.Errors).Message);

        var typedValidation = Result.ValidationFailure<int>(["Invalid."]);
        Assert.Equal(ResultErrorType.Validation, Assert.Single(typedValidation.Errors).Type);
    }

    [Fact]
    public void CreateFailureSupportsNonGenericAndGenericResults()
    {
        var errors = new[] { new ResultError(ResultErrorType.Forbidden, "Denied.") };

        var nonGeneric = Result.CreateFailure<Result>(errors);
        Assert.False(nonGeneric.IsSuccess);
        Assert.Equal("Denied.", Assert.Single(nonGeneric.Errors).Message);

        var generic = Result.CreateFailure<Result<string>>(errors);
        Assert.False(generic.IsSuccess);
        Assert.Null(generic.Value);
        Assert.Equal("Denied.", Assert.Single(generic.Errors).Message);
    }

    [Fact]
    public void PermissionCatalogHasUniqueKeysAndRoleDefaults()
    {
        Assert.Equal(PermissionCatalog.All.Count, PermissionCatalog.All.Select(permission => permission.Key).Distinct().Count());
        Assert.Contains(PermissionCatalog.All, permission => permission.Key == PermissionCatalog.PositionsRead);
        Assert.All(PermissionCatalog.All, permission => Assert.False(string.IsNullOrWhiteSpace(permission.Action)));
        Assert.Contains(PermissionCatalog.All, permission => permission.Action == PermissionCatalog.WriteAction);
        Assert.Equal(PermissionCatalog.All.Count, PermissionCatalog.DefaultPermissionsFor(PermissionCatalog.AdminRole).Count);
        Assert.Contains(PermissionCatalog.PositionsExecute, PermissionCatalog.DefaultPermissionsFor(PermissionCatalog.HrRole));
        Assert.Contains(PermissionCatalog.EmployeesRead, PermissionCatalog.DefaultPermissionsFor(PermissionCatalog.LegalRole));
        Assert.Contains(PermissionCatalog.PositionsRead, PermissionCatalog.DefaultPermissionsFor(PermissionCatalog.ManagerRole));
        Assert.Contains(PermissionCatalog.PositionsRead, PermissionCatalog.DefaultPermissionsFor(PermissionCatalog.EmployeeRole));
        Assert.Contains(PermissionCatalog.PositionsRead, PermissionCatalog.DefaultPermissionsFor(PermissionCatalog.ProspectRole));
        Assert.Empty(PermissionCatalog.DefaultPermissionsFor("Unknown"));
        Assert.Equal([AuditOutcomeCatalog.Success, AuditOutcomeCatalog.Denied, AuditOutcomeCatalog.Failure], AuditOutcomeCatalog.All);
    }

    [Fact]
    public async Task AuditBehaviorRecordsFailureResultAndExceptions()
    {
        using var host = new TestApplicationHost();
        host.Authorize();

        var failure = await host.Mediator.Send(new FailingAuditedRequest(), TestContext.Current.CancellationToken);
        Assert.False(failure.IsSuccess);
        var failureAudit = Assert.Single(host.Audit.Entries);
        Assert.Equal(AuditOutcomeCatalog.Failure, failureAudit.Outcome);
        Assert.Equal("Expected failure.", failureAudit.Details);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => host.Mediator.Send(new ThrowingAuditedRequest(), TestContext.Current.CancellationToken));
        var exceptionAudit = host.Audit.Entries[1];
        Assert.Equal(AuditOutcomeCatalog.Failure, exceptionAudit.Outcome);
        Assert.Contains(nameof(InvalidOperationException), exceptionAudit.Details, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ValidationBehaviorPassesNonValidatableRequestsAndValidationErrorsShortCircuit()
    {
        using var host = new TestApplicationHost();
        host.Authorize();

        var unvalidated = await host.Mediator.Send(new NonValidatableRequest(), TestContext.Current.CancellationToken);
        Assert.True(unvalidated.IsSuccess);
        Assert.True(unvalidated.Value);

        var invalid = await host.Mediator.Send(new InvalidRequest(), TestContext.Current.CancellationToken);
        Assert.False(invalid.IsSuccess);
        Assert.Equal(ResultErrorType.Validation, Assert.Single(invalid.Errors).Type);
    }

    [Fact]
    public async Task TransactionBehaviorWrapsTransactionalRequestsOnly()
    {
        using var host = new TestApplicationHost();
        host.Authorize();

        var transactional = await host.Mediator.Send(new TransactionalRequest(), TestContext.Current.CancellationToken);
        Assert.True(transactional.IsSuccess);
        Assert.Equal(1, host.UnitOfWork.Calls);

        var nonTransactional = await host.Mediator.Send(
            new NonValidatableRequest(),
            TestContext.Current.CancellationToken);
        Assert.True(nonTransactional.IsSuccess);
        Assert.Equal(1, host.UnitOfWork.Calls);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => host.Mediator.Send(new ThrowingTransactionalRequest(), TestContext.Current.CancellationToken));
        Assert.Equal(2, host.UnitOfWork.Calls);
    }

    public sealed class TransactionalRequest : IRequest<Result<bool>>, ITransactionalRequest;

    public sealed class ThrowingTransactionalRequest : IRequest<Result>, ITransactionalRequest;

    public sealed class FailingAuditedRequest : IRequest<Result>, IAuditedRequest
    {
        public string AuditAction => "test.failure";
        public string EntityType => "Test";
    }

    public sealed class ThrowingAuditedRequest : IRequest<Result>, IAuditedRequest
    {
        public string AuditAction => "test.throw";
        public string EntityType => "Test";
    }

    public sealed class NonValidatableRequest : IRequest<Result<bool>>;

    public sealed class InvalidRequest : IRequest<Result>, IValidatable
    {
        public IReadOnlyList<ResultError> Validate(DateTime utcNow) =>
            [new ResultError(ResultErrorType.Validation, "Invalid request.")];
    }

    public sealed class TestRequestHandler :
        IRequestHandler<FailingAuditedRequest, Result>,
        IRequestHandler<ThrowingAuditedRequest, Result>,
        IRequestHandler<NonValidatableRequest, Result<bool>>,
        IRequestHandler<InvalidRequest, Result>,
        IRequestHandler<TransactionalRequest, Result<bool>>,
        IRequestHandler<ThrowingTransactionalRequest, Result>
    {
        public Task<Result<bool>> Handle(TransactionalRequest request, CancellationToken cancellationToken) =>
            Task.FromResult(Result.Success(true));

        public Task<Result> Handle(ThrowingTransactionalRequest request, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("Boom.");

        public Task<Result> Handle(FailingAuditedRequest request, CancellationToken cancellationToken) =>
            Task.FromResult(Result.Failure(new ResultError(ResultErrorType.Failure, "Expected failure.")));

        public Task<Result> Handle(ThrowingAuditedRequest request, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("Boom.");

        public Task<Result<bool>> Handle(NonValidatableRequest request, CancellationToken cancellationToken) =>
            Task.FromResult(Result.Success(true));

        public Task<Result> Handle(InvalidRequest request, CancellationToken cancellationToken) =>
            Task.FromResult(Result.Success());
    }
}
