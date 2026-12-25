using HRManager.Application;
using HRManager.Application.Auth;
using HRManager.Application.Common;
using HRManager.Application.Security;
using HRManager.Domain.Interfaces;
using MediatR;
using Microsoft.Extensions.DependencyInjection;

namespace HRManager.Tests.Support;

internal sealed class FakeCurrentUser : ICurrentUser
{
    public Guid? UserId { get; set; }
    public string? UserName { get; set; }
    public bool? IsAuthenticatedOverride { get; set; }
    public bool IsAuthenticated => IsAuthenticatedOverride ?? UserId.HasValue;

    public Task<CurrentUserInfo> GetCurrentUserAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(new CurrentUserInfo(UserId, UserName, IsAuthenticated));
}

internal sealed class FakePermissionService : IPermissionService
{
    private readonly HashSet<(Guid UserId, string PermissionKey)> _grants = [];
    private readonly HashSet<(Guid UserId, string GroupName)> _groups = [];

    public void Grant(Guid userId, string permissionKey) => _grants.Add((userId, permissionKey));

    public void Revoke(Guid userId, string permissionKey) => _grants.Remove((userId, permissionKey));

    public void AddToGroup(Guid userId, string groupName) => _groups.Add((userId, groupName));

    public Task<bool> HasPermissionAsync(Guid userId, string permissionKey, CancellationToken cancellationToken = default) =>
        Task.FromResult(_grants.Contains((userId, permissionKey)));

    public Task<IReadOnlyList<string>> GetPermissionsAsync(
        Guid userId,
        CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<string>>(
            _grants
                .Where(grant => grant.UserId == userId)
                .Select(grant => grant.PermissionKey)
                .OrderBy(key => key, StringComparer.Ordinal)
                .ToList());

    public Task<bool> IsInGroupAsync(Guid userId, string groupName, CancellationToken cancellationToken = default) =>
        Task.FromResult(_groups.Contains((userId, groupName)));
}

internal sealed class RecordingAuditWriter : IAuditWriter
{
    public List<AuditLogEntry> Entries { get; } = [];

    public Task WriteAsync(AuditLogEntry entry, CancellationToken cancellationToken = default)
    {
        Entries.Add(entry);
        return Task.CompletedTask;
    }
}

internal sealed class RecordingUnitOfWork : IUnitOfWork
{
    public int Calls { get; private set; }

    public async Task<T> ExecuteInTransactionAsync<T>(
        Func<CancellationToken, Task<T>> operation,
        CancellationToken cancellationToken = default)
    {
        Calls++;
        return await operation(cancellationToken);
    }
}

internal sealed class FixedTimeProvider : TimeProvider
{
    private readonly DateTimeOffset _utcNow;

    public FixedTimeProvider(DateTimeOffset utcNow)
    {
        _utcNow = utcNow;
    }

    public override DateTimeOffset GetUtcNow() => _utcNow;
}

internal sealed class TestApplicationHost : IDisposable
{
    public static readonly DateTimeOffset UtcNow = new(2026, 1, 2, 3, 4, 5, TimeSpan.Zero);

    private readonly ServiceProvider _services;

    public TestApplicationHost()
    {
        var services = new ServiceCollection();
        services.AddApplication();
        services.AddMediatR(configuration =>
            configuration.RegisterServicesFromAssembly(typeof(TestApplicationHost).Assembly));
        services.AddSingleton<IEmployeeRepository>(Employees);
        services.AddSingleton<IPositionRepository>(Positions);
        services.AddSingleton<ITimesheetRepository>(Timesheets);
        services.AddSingleton<ITimesheetStatusRepository>(TimesheetStatuses);
        services.AddSingleton<IAccountStore>(Accounts);
        services.AddSingleton<IAuthLookupRepository>(AuthLookups);
        services.AddSingleton<IPermissionGroupStore>(PermissionGroups);
        services.AddSingleton<IJobRequestRepository>(JobRequests);
        services.AddSingleton<IPositionApplicationRepository>(Applications);
        services.AddSingleton<IRecruitmentLookupRepository>(RecruitmentLookups);
        services.AddSingleton<ICurrentUser>(CurrentUser);
        services.AddSingleton<IPermissionService>(Permissions);
        services.AddSingleton<IAuditWriter>(Audit);
        services.AddSingleton<IUnitOfWork>(UnitOfWork);
        services.AddSingleton<TimeProvider>(new FixedTimeProvider(UtcNow));
        Applications.PositionNameResolver = positionId =>
            Positions.Items.FirstOrDefault(position => position.Id == positionId)?.Name ?? string.Empty;
        _services = services.BuildServiceProvider();
    }

    public RecordingEmployeeRepository Employees { get; } = new();
    public RecordingPositionRepository Positions { get; } = new();
    public RecordingTimesheetRepository Timesheets { get; } = new();
    public RecordingTimesheetStatusRepository TimesheetStatuses { get; } = new();
    public RecordingAccountStore Accounts { get; } = new();
    public RecordingAuthLookupRepository AuthLookups { get; } = new();
    public RecordingPermissionGroupStore PermissionGroups { get; } = new();
    public RecordingJobRequestRepository JobRequests { get; } = new();
    public RecordingPositionApplicationRepository Applications { get; } = new();
    public RecordingRecruitmentLookupRepository RecruitmentLookups { get; } = new();
    public RecordingAuditWriter Audit { get; } = new();
    public RecordingUnitOfWork UnitOfWork { get; } = new();
    public FakeCurrentUser CurrentUser { get; } = new();
    public FakePermissionService Permissions { get; } = new();
    public IMediator Mediator => _services.GetRequiredService<IMediator>();

    public Guid Authorize(params string[] permissionKeys)
    {
        var userId = Guid.NewGuid();
        CurrentUser.UserId = userId;
        CurrentUser.UserName = "test-user@example.com";

        foreach (var permissionKey in permissionKeys)
            Permissions.Grant(userId, permissionKey);

        return userId;
    }

    public Guid AuthorizeAdmin()
    {
        var userId = Authorize(PermissionCatalog.DefaultPermissionsFor(PermissionCatalog.AdminRole).ToArray());
        Permissions.AddToGroup(userId, PermissionCatalog.AdminRole);
        return userId;
    }

    public void Dispose() => _services.Dispose();
}
