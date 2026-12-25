using HRManager.Application.Auth;
using HRManager.Application.Common;
using HRManager.Application.Security;
using HRManager.Domain.Entities;
using HRManager.Domain.Interfaces;
using HRManager.Infrastructure;
using HRManager.Infrastructure.Context;
using HRManager.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.MsSql;
using Testcontainers.PostgreSql;

namespace HRManager.Tests.Integration.Infrastructure;

[Trait("Category", "Integration")]
public sealed class IdentityInfrastructureTests
{
    [Fact]
    public async Task IdentityPermissionsAuditAndRepositoriesPersistInPostgreSql()
    {
        var container = new PostgreSqlBuilder("postgres:17-alpine")
            .WithDatabase("hrmanager_tests")
            .Build();

        var cancellationToken = TestContext.Current.CancellationToken;
        await container.StartAsync(cancellationToken);
        try
        {
            await VerifyAsync("Postgres", container.GetConnectionString(), cancellationToken);
        }
        finally
        {
            await container.DisposeAsync();
        }
    }

    [Fact]
    public async Task IdentityPermissionsAuditAndRepositoriesPersistInSqlServer()
    {
        var container = new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest")
            .WithDatabase("hrmanager_tests")
            .Build();

        var cancellationToken = TestContext.Current.CancellationToken;
        await container.StartAsync(cancellationToken);
        try
        {
            await VerifyAsync("SqlServer", container.GetConnectionString(), cancellationToken);
        }
        finally
        {
            await container.DisposeAsync();
        }
    }

    private static async Task VerifyAsync(string provider, string connectionString, CancellationToken cancellationToken)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Database:Provider"] = provider,
                ["ConnectionStrings:DefaultConnection"] = connectionString
            })
            .Build();

        var services = new ServiceCollection();
        services.AddInfrastructure(configuration);
        await using var serviceProvider = services.BuildServiceProvider();

        using (var scope = serviceProvider.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var migrator = context.GetService<IMigrator>();
            var initialMigration = context.Database.GetMigrations()
                .Single(migration => migration.EndsWith("_InitialCreate", StringComparison.Ordinal));
            var legacyPermissionId = Guid.NewGuid();
            var legacyAuditId = Guid.NewGuid();
            var legacyCreatedAtUtc = new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc);

            await migrator.MigrateAsync(initialMigration, cancellationToken);
            if (provider == "SqlServer")
            {
                await context.Database.ExecuteSqlAsync(
                    $"""
                    INSERT INTO [Permissions] ([Id], [Key], [Resource], [Action], [Description], [IsDeleted], [CreatedAtUtc])
                    VALUES ({legacyPermissionId}, {"legacy.write"}, {"legacy"}, {1}, {"Legacy permission"}, {false}, {legacyCreatedAtUtc});

                    INSERT INTO [AuditLogs] ([Id], [Action], [EntityType], [Outcome], [IsDeleted], [CreatedAtUtc])
                    VALUES ({legacyAuditId}, {"legacy.action"}, {"Legacy"}, {2}, {false}, {legacyCreatedAtUtc});
                    """,
                    cancellationToken);
            }
            else
            {
                await context.Database.ExecuteSqlAsync(
                    $"""
                    INSERT INTO "Permissions" ("Id", "Key", "Resource", "Action", "Description", "IsDeleted", "CreatedAtUtc")
                    VALUES ({legacyPermissionId}, {"legacy.write"}, {"legacy"}, {1}, {"Legacy permission"}, {false}, {legacyCreatedAtUtc});

                    INSERT INTO "AuditLogs" ("Id", "Action", "EntityType", "Outcome", "IsDeleted", "CreatedAtUtc")
                    VALUES ({legacyAuditId}, {"legacy.action"}, {"Legacy"}, {2}, {false}, {legacyCreatedAtUtc});
                    """,
                    cancellationToken);
            }

            await context.Database.MigrateAsync(cancellationToken);
            var migratedPermission = await context.Permissions
                .Include(permission => permission.Action)
                .SingleAsync(permission => permission.Id == legacyPermissionId, cancellationToken);
            Assert.Equal(PermissionCatalog.WriteAction, migratedPermission.Action.Name);
            var migratedAudit = await context.AuditLogs
                .Include(auditLog => auditLog.Outcome)
                .SingleAsync(auditLog => auditLog.Id == legacyAuditId, cancellationToken);
            Assert.Equal(AuditOutcomeCatalog.Failure, migratedAudit.Outcome.Name);

            context.ChangeTracker.Clear();
            await migrator.MigrateAsync(initialMigration, cancellationToken);
            context.ChangeTracker.Clear();
            await context.Database.MigrateAsync(cancellationToken);

            var preservedPermission = await context.Permissions
                .Include(permission => permission.Action)
                .SingleAsync(permission => permission.Id == legacyPermissionId, cancellationToken);
            Assert.Equal(PermissionCatalog.WriteAction, preservedPermission.Action.Name);
            var preservedAudit = await context.AuditLogs
                .Include(auditLog => auditLog.Outcome)
                .SingleAsync(auditLog => auditLog.Id == legacyAuditId, cancellationToken);
            Assert.Equal(AuditOutcomeCatalog.Failure, preservedAudit.Outcome.Name);

            Assert.Equal(
                PermissionCatalog.All.Select(permission => permission.Action).Distinct(StringComparer.Ordinal).Count(),
                await context.PermissionActions.CountAsync(cancellationToken));
            Assert.Equal(
                AuditOutcomeCatalog.All.Count,
                await context.AuditOutcomes.CountAsync(cancellationToken));

            // Seeding must also restore lookup rows when they are missing.
            await context.Permissions.ExecuteDeleteAsync(cancellationToken);
            await context.AuditLogs.ExecuteDeleteAsync(cancellationToken);
            await context.PermissionActions.ExecuteDeleteAsync(cancellationToken);
            await context.AuditOutcomes.ExecuteDeleteAsync(cancellationToken);
        }

        var seedOptions = new SeedOptions("admin@example.com", "Admin123!", "Administrator");
        await IdentitySeeder.SeedAsync(serviceProvider, seedOptions, cancellationToken);
        await IdentitySeeder.SeedAsync(serviceProvider, seedOptions, cancellationToken);

        using (var scope = serviceProvider.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

            Assert.Equal(PermissionCatalog.All.Count, await context.Permissions.CountAsync(cancellationToken));
            Assert.Equal(
                PermissionCatalog.All.Select(permission => permission.Action).Distinct(StringComparer.Ordinal).Count(),
                await context.PermissionActions.CountAsync(cancellationToken));
            Assert.Equal(
                AuditOutcomeCatalog.All.Count,
                await context.AuditOutcomes.CountAsync(cancellationToken));
            Assert.Equal(
                IdentityProviderCatalog.All.Count,
                await context.IdentityProviders.CountAsync(cancellationToken));
            Assert.Equal(
                ConsentTypeCatalog.All.Count,
                await context.ConsentTypes.CountAsync(cancellationToken));
            Assert.Equal(
                JobRequestStatusCatalog.All.Count,
                await context.JobRequestStatuses.CountAsync(cancellationToken));
            Assert.Equal(
                ApplicationStatusCatalog.All.Count,
                await context.PositionApplicationStatuses.CountAsync(cancellationToken));
            Assert.Equal(
                PermissionCatalog.Roles.Count,
                await context.RolePermissions.Select(rolePermission => rolePermission.RoleId).Distinct().CountAsync(cancellationToken));

            var seededPermissions = await context.Permissions
                .Include(permission => permission.Action)
                .ToListAsync(cancellationToken);
            foreach (var definition in PermissionCatalog.All)
            {
                var seeded = Assert.Single(seededPermissions, permission => permission.Key == definition.Key);
                Assert.Equal(definition.Action, seeded.Action.Name);
                Assert.Equal(seeded.Action.Id, seeded.ActionId);
            }

            var admin = await userManager.FindByEmailAsync("admin@example.com");
            Assert.NotNull(admin);
            Assert.Equal("Administrator", admin.DisplayName);
            Assert.True(await userManager.IsInRoleAsync(admin, PermissionCatalog.AdminRole));

            var permissionService = scope.ServiceProvider.GetRequiredService<IPermissionService>();
            Assert.True(await permissionService.HasPermissionAsync(admin.Id, PermissionCatalog.PositionsWrite, cancellationToken));
            Assert.False(await permissionService.HasPermissionAsync(admin.Id, "unknown.permission", cancellationToken));
            var adminPermissions = await permissionService.GetPermissionsAsync(admin.Id, cancellationToken);
            Assert.Equal(PermissionCatalog.All.Count, adminPermissions.Count);
            Assert.Contains(PermissionCatalog.PositionsWrite, adminPermissions);
            Assert.True(await permissionService.IsInGroupAsync(admin.Id, PermissionCatalog.AdminRole, cancellationToken));
            Assert.False(await permissionService.IsInGroupAsync(admin.Id, "MissingGroup", cancellationToken));

            var employeeUser = new ApplicationUser
            {
                UserName = "employee@example.com",
                Email = "employee@example.com",
                EmailConfirmed = true
            };
            Assert.True((await userManager.CreateAsync(employeeUser, "Employee123!")).Succeeded);
            Assert.True((await userManager.AddToRoleAsync(employeeUser, PermissionCatalog.EmployeeRole)).Succeeded);
            Assert.True(await permissionService.HasPermissionAsync(employeeUser.Id, PermissionCatalog.PositionsRead, cancellationToken));
            Assert.False(await permissionService.HasPermissionAsync(employeeUser.Id, PermissionCatalog.PositionsWrite, cancellationToken));
            var employeePermissions = await permissionService.GetPermissionsAsync(employeeUser.Id, cancellationToken);
            Assert.Contains(PermissionCatalog.PositionsRead, employeePermissions);
            Assert.DoesNotContain(PermissionCatalog.PositionsWrite, employeePermissions);
            Assert.False(await permissionService.IsInGroupAsync(employeeUser.Id, PermissionCatalog.AdminRole, cancellationToken));

            var permissionGroupStore = scope.ServiceProvider.GetRequiredService<IPermissionGroupStore>();
            var permissionSnapshot = await permissionGroupStore.GetSnapshotAsync(cancellationToken);
            Assert.Equal(PermissionCatalog.Roles.Count, permissionSnapshot.Groups.Count);
            Assert.Equal(PermissionCatalog.All.Count, permissionSnapshot.Permissions.Count);
            Assert.Contains(
                permissionSnapshot.Users,
                user => user.UserId == admin.Id
                    && user.GroupIds.Contains(permissionSnapshot.Groups.Single(group => group.Name == PermissionCatalog.AdminRole).GroupId));
            Assert.Contains(
                permissionSnapshot.Users,
                user => user.UserId == employeeUser.Id
                    && user.GroupIds.Contains(permissionSnapshot.Groups.Single(group => group.Name == PermissionCatalog.EmployeeRole).GroupId));

            var employeeGroupId = permissionSnapshot.Groups
                .Single(group => group.Name == PermissionCatalog.EmployeeRole)
                .GroupId;
            var updatedTemplate = await permissionGroupStore.UpdateGroupPermissionsAsync(
                employeeGroupId,
                [PermissionCatalog.TimesheetsRead, PermissionCatalog.PositionsWrite],
                cancellationToken);
            Assert.True(updatedTemplate.IsSuccess);
            Assert.False(await permissionService.HasPermissionAsync(employeeUser.Id, PermissionCatalog.PositionsRead, cancellationToken));
            Assert.True(await permissionService.HasPermissionAsync(employeeUser.Id, PermissionCatalog.PositionsWrite, cancellationToken));

            await IdentitySeeder.SeedAsync(serviceProvider, seedOptions, cancellationToken);
            Assert.False(await permissionService.HasPermissionAsync(employeeUser.Id, PermissionCatalog.PositionsRead, cancellationToken));
            Assert.True(await permissionService.HasPermissionAsync(employeeUser.Id, PermissionCatalog.PositionsWrite, cancellationToken));

            var unknownPermissionUpdate = await permissionGroupStore.UpdateGroupPermissionsAsync(
                employeeGroupId, ["unknown.permission"], cancellationToken);
            Assert.False(unknownPermissionUpdate.IsSuccess);
            Assert.Contains(
                unknownPermissionUpdate.Errors,
                error => error.Message == "Permission 'unknown.permission' was not found.");

            var unknownGroupAssignment = await permissionGroupStore.UpdateUserGroupsAsync(
                employeeUser.Id, [Guid.NewGuid()], cancellationToken);
            Assert.False(unknownGroupAssignment.IsSuccess);

            var restoredTemplate = await permissionGroupStore.UpdateGroupPermissionsAsync(
                employeeGroupId,
                [PermissionCatalog.TimesheetsRead, PermissionCatalog.PositionsWrite, PermissionCatalog.PositionsRead],
                cancellationToken);
            Assert.True(restoredTemplate.IsSuccess);
            Assert.True(await permissionService.HasPermissionAsync(employeeUser.Id, PermissionCatalog.PositionsRead, cancellationToken));

            var managerGroupId = permissionSnapshot.Groups
                .Single(group => group.Name == PermissionCatalog.ManagerRole)
                .GroupId;
            var reassignedGroups = await permissionGroupStore.UpdateUserGroupsAsync(
                employeeUser.Id,
                [managerGroupId],
                cancellationToken);
            Assert.True(reassignedGroups.IsSuccess);
            Assert.False(await permissionService.IsInGroupAsync(employeeUser.Id, PermissionCatalog.EmployeeRole, cancellationToken));
            Assert.True(await permissionService.IsInGroupAsync(employeeUser.Id, PermissionCatalog.ManagerRole, cancellationToken));
            Assert.True(await permissionService.HasPermissionAsync(employeeUser.Id, PermissionCatalog.TimesheetsExecute, cancellationToken));
            Assert.False(await permissionService.HasPermissionAsync(employeeUser.Id, PermissionCatalog.TimesheetsWrite, cancellationToken));
            var missingGroupUpdate = await permissionGroupStore.UpdateGroupPermissionsAsync(
                Guid.NewGuid(), [PermissionCatalog.PositionsRead], cancellationToken);
            Assert.False(missingGroupUpdate.IsSuccess);
            var missingUserUpdate = await permissionGroupStore.UpdateUserGroupsAsync(
                Guid.NewGuid(), [managerGroupId], cancellationToken);
            Assert.False(missingUserUpdate.IsSuccess);

            var auditWriter = scope.ServiceProvider.GetRequiredService<IAuditWriter>();
            var occurredAtUtc = new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc);
            await auditWriter.WriteAsync(
                new AuditLogEntry(
                    "positions.create",
                    "Position",
                    "target",
                    AuditOutcomeCatalog.Success,
                    "Created",
                    admin.Id,
                    admin.UserName,
                    occurredAtUtc),
                cancellationToken);
            var auditLog = await context.AuditLogs
                .Include(log => log.Outcome)
                .SingleAsync(log => log.Action == "positions.create", cancellationToken);
            Assert.Equal("Position", auditLog.EntityType);
            Assert.Equal("target", auditLog.Target);
            Assert.Equal(AuditOutcomeCatalog.Success, auditLog.Outcome.Name);
            Assert.Equal(auditLog.Outcome.Id, auditLog.OutcomeId);
            Assert.Equal(occurredAtUtc, auditLog.CreatedAtUtc);
            Assert.Equal(admin.Id, auditLog.CreatedById);

            var positionRepository = scope.ServiceProvider.GetRequiredService<IPositionRepository>();
            var position = new Position("Developer", "Builds software", 1);
            await positionRepository.AddAsync(position, cancellationToken);
            await positionRepository.RemoveAsync(position.Id, cancellationToken);
            Assert.Null(await positionRepository.GetByIdAsync(position.Id, cancellationToken));
            Assert.Empty(await positionRepository.GetAllAsync(cancellationToken));

            var employeeRepository = scope.ServiceProvider.GetRequiredService<IEmployeeRepository>();
            var employee = new Employee("Jane Doe", new DateTime(1990, 5, 20), new DateTime(2024, 1, 1));
            await employeeRepository.AddAsync(employee, cancellationToken);
            var storedEmployee = await employeeRepository.GetByIdAsync(employee.Id, cancellationToken);
            Assert.NotNull(storedEmployee);
            Assert.Equal("Jane Doe", storedEmployee.Name);

            storedEmployee.ChangeName("Jane Smith");
            await employeeRepository.UpdateAsync(storedEmployee, cancellationToken);
            Assert.Equal("Jane Smith", (await employeeRepository.GetByIdAsync(employee.Id, cancellationToken))!.Name);
            context.ChangeTracker.Clear();
            IReadOnlyList<Employee> employees = await employeeRepository.GetAllAsync(cancellationToken);
            Assert.Single(employees);
            Assert.Empty(context.ChangeTracker.Entries<Employee>());

            await employeeRepository.RemoveAsync(employee.Id, cancellationToken);
            Assert.Null(await employeeRepository.GetByIdAsync(employee.Id, cancellationToken));

            var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                unitOfWork.ExecuteInTransactionAsync<bool>(async token =>
                {
                    await positionRepository.AddAsync(
                        new Position("Rolled Back", "Must not persist", 1),
                        token);
                    throw new InvalidOperationException("Rollback.");
                }, cancellationToken));
            Assert.DoesNotContain(
                await positionRepository.GetAllAsync(cancellationToken),
                position => position.Name == "Rolled Back");

            var committedId = await unitOfWork.ExecuteInTransactionAsync(
                async token =>
                {
                    var committed = new Position("Committed", "Must persist", 1);
                    await positionRepository.AddAsync(committed, token);
                    return committed.Id;
                },
                cancellationToken);
            Assert.NotNull(await positionRepository.GetByIdAsync(committedId, cancellationToken));

            var nestedId = await unitOfWork.ExecuteInTransactionAsync(
                async outerToken => await unitOfWork.ExecuteInTransactionAsync(
                    async innerToken =>
                    {
                        var nested = new Position("Nested", "Reuses transaction", 1);
                        await positionRepository.AddAsync(nested, innerToken);
                        return nested.Id;
                    },
                    outerToken),
                cancellationToken);
            Assert.NotNull(await positionRepository.GetByIdAsync(nestedId, cancellationToken));

            var recruitmentPosition = new Position("Recruitment Role", "Hires people", 1);
            await positionRepository.AddAsync(recruitmentPosition, cancellationToken);
            var firstQuestion = new PositionQuestion(
                recruitmentPosition.Id,
                "Why apply?",
                0,
                isRequired: true);
            await positionRepository.ReplaceQuestionsAsync(
                recruitmentPosition.Id,
                [firstQuestion],
                cancellationToken);
            var storedQuestions = await positionRepository.GetQuestionsAsync(
                recruitmentPosition.Id,
                cancellationToken);
            Assert.Equal("Why apply?", Assert.Single(storedQuestions).Prompt);
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                positionRepository.ReplaceQuestionsAsync(
                    recruitmentPosition.Id,
                    [new PositionQuestion(Guid.NewGuid(), "Wrong position", 0, false)],
                    cancellationToken));

            var secondQuestion = new PositionQuestion(
                recruitmentPosition.Id,
                "Availability?",
                0,
                isRequired: false);
            await positionRepository.ReplaceQuestionsAsync(
                recruitmentPosition.Id,
                [secondQuestion],
                cancellationToken);
            var activeQuestions = await positionRepository.GetQuestionsAsync(
                recruitmentPosition.Id,
                cancellationToken);
            Assert.Equal("Availability?", Assert.Single(activeQuestions).Prompt);

            var recruitmentLookupRepository = scope.ServiceProvider.GetRequiredService<IRecruitmentLookupRepository>();
            var submittedJobRequestStatus = await recruitmentLookupRepository.GetJobRequestStatusAsync(
                JobRequestStatusCatalog.Submitted,
                cancellationToken);
            Assert.NotNull(submittedJobRequestStatus);
            Assert.Null(await recruitmentLookupRepository.GetJobRequestStatusAsync("Missing", cancellationToken));
            var submittedApplicationStatus = await recruitmentLookupRepository.GetPositionApplicationStatusAsync(
                ApplicationStatusCatalog.Submitted,
                cancellationToken);
            Assert.NotNull(submittedApplicationStatus);
            Assert.Null(await recruitmentLookupRepository.GetPositionApplicationStatusAsync("Missing", cancellationToken));

            var jobRequestRepository = scope.ServiceProvider.GetRequiredService<IJobRequestRepository>();
            var jobRequest = new JobRequest(
                admin.Id,
                "Developer",
                "Builds software",
                "Team growth",
                submittedJobRequestStatus);
            await jobRequestRepository.AddAsync(jobRequest, cancellationToken);
            var fetchedJobRequest = await jobRequestRepository.GetByIdAsync(jobRequest.Id, cancellationToken);
            Assert.NotNull(fetchedJobRequest);
            Assert.Equal(JobRequestStatusCatalog.Submitted, fetchedJobRequest.Status.Name);
            var readOnlyJobRequest = await jobRequestRepository.GetByIdReadOnlyAsync(jobRequest.Id, cancellationToken);
            Assert.NotNull(readOnlyJobRequest);
            Assert.Contains(
                await jobRequestRepository.GetAllReadOnlyAsync(cancellationToken),
                item => item.Id == jobRequest.Id);
            Assert.Null(await jobRequestRepository.GetByIdReadOnlyAsync(Guid.NewGuid(), cancellationToken));
            var approvedJobRequestStatus = await recruitmentLookupRepository.GetJobRequestStatusAsync(
                JobRequestStatusCatalog.Approved,
                cancellationToken);
            Assert.NotNull(approvedJobRequestStatus);
            fetchedJobRequest.ChangeStatus(approvedJobRequestStatus, admin.Id, occurredAtUtc);
            await jobRequestRepository.UpdateAsync(fetchedJobRequest, cancellationToken);
            context.ChangeTracker.Clear();
            var updatedJobRequest = await jobRequestRepository.GetByIdReadOnlyAsync(jobRequest.Id, cancellationToken);
            Assert.NotNull(updatedJobRequest);
            Assert.Equal(JobRequestStatusCatalog.Approved, updatedJobRequest.Status.Name);
            Assert.Equal(admin.Id, updatedJobRequest.ReviewedById);

            var positionApplicationRepository =
                scope.ServiceProvider.GetRequiredService<IPositionApplicationRepository>();
            var currentSubmittedApplicationStatus =
                await recruitmentLookupRepository.GetPositionApplicationStatusAsync(
                    ApplicationStatusCatalog.Submitted,
                    cancellationToken);
            Assert.NotNull(currentSubmittedApplicationStatus);
            var positionApplication = new PositionApplication(
                recruitmentPosition.Id,
                "Jane Doe",
                "jane@example.com",
                "+351 912 345 678",
                "jane.txt",
                "Jane Doe CV",
                currentSubmittedApplicationStatus);
            positionApplication.AddAnswer(secondQuestion, "Immediately");
            await positionApplicationRepository.AddAsync(positionApplication, cancellationToken);
            var fetchedApplication = await positionApplicationRepository.GetByIdAsync(
                positionApplication.Id,
                cancellationToken);
            Assert.NotNull(fetchedApplication);
            Assert.Equal(ApplicationStatusCatalog.Submitted, fetchedApplication.Status.Name);
            Assert.Single(fetchedApplication.Answers);
            var readOnlyApplication = await positionApplicationRepository.GetByIdReadOnlyAsync(
                positionApplication.Id,
                cancellationToken);
            Assert.NotNull(readOnlyApplication);
            var allApplications = await positionApplicationRepository.GetAllReadOnlyAsync(cancellationToken);
            var storedApplication = Assert.Single(allApplications, item => item.Application.Id == positionApplication.Id);
            Assert.Equal("Recruitment Role", storedApplication.PositionName);
            Assert.Null(await positionApplicationRepository.GetByIdReadOnlyAsync(Guid.NewGuid(), cancellationToken));
            context.ChangeTracker.Clear();
            var detachedApplication = await positionApplicationRepository.GetByIdReadOnlyAsync(
                positionApplication.Id,
                cancellationToken);
            Assert.NotNull(detachedApplication);
            var reviewedApplicationStatus = await recruitmentLookupRepository.GetPositionApplicationStatusAsync(
                ApplicationStatusCatalog.Reviewed,
                cancellationToken);
            Assert.NotNull(reviewedApplicationStatus);
            detachedApplication.ChangeStatus(reviewedApplicationStatus);
            await positionApplicationRepository.UpdateAsync(detachedApplication, cancellationToken);
            context.ChangeTracker.Clear();
            var verifiedApplication = await positionApplicationRepository.GetByIdReadOnlyAsync(
                positionApplication.Id,
                cancellationToken);
            Assert.NotNull(verifiedApplication);
            Assert.Equal(ApplicationStatusCatalog.Reviewed, verifiedApplication.Status.Name);

            var relatedEmployee = new Employee("Alex Doe", new DateTime(1991, 6, 15), new DateTime(2024, 2, 1));
            var department = new Department("Engineering", "Builds products");
            relatedEmployee.AssignDepartment(department);
            var contactType = new ContactType("Email");
            var contact = new Contact(contactType, "alex@example.com");
            contact.AssignEmployee(relatedEmployee);
            var contract = new Contract("/contracts/alex.pdf", "application/pdf", relatedEmployee.Id, occurredAtUtc);
            var eventType = new HREventType("Vacation", "Annual leave", "#00FF00", true);
            var hrEvent = new HREvent(
                relatedEmployee.Id,
                eventType.Id,
                occurredAtUtc,
                occurredAtUtc.AddHours(2),
                100m,
                "Trip");
            var document = new Document("/documents/trip.pdf", admin.Id, occurredAtUtc);
            hrEvent.AddDocument(document);
            var salary = new BaseSalary(relatedEmployee.Id, contract.Id, 2500m);

            await context.Employees.AddAsync(relatedEmployee, cancellationToken);
            await context.Departments.AddAsync(department, cancellationToken);
            await context.ContactTypes.AddAsync(contactType, cancellationToken);
            await context.Contacts.AddAsync(contact, cancellationToken);
            await context.Contracts.AddAsync(contract, cancellationToken);
            await context.HREventTypes.AddAsync(eventType, cancellationToken);
            await context.HREvents.AddAsync(hrEvent, cancellationToken);
            await context.Documents.AddAsync(document, cancellationToken);
            await context.BaseSalaries.AddAsync(salary, cancellationToken);
            await context.SaveChangesAsync(cancellationToken);
            context.ChangeTracker.Clear();

            var storedRelatedEmployee = await context.Employees
                .Include(employee => employee.Department)
                .SingleAsync(employee => employee.Id == relatedEmployee.Id, cancellationToken);
            Assert.Equal("Engineering", storedRelatedEmployee.Department?.Name);
            var storedContact = await context.Contacts
                .Include(item => item.ContactType)
                .SingleAsync(item => item.Id == contact.Id, cancellationToken);
            Assert.Equal("alex@example.com", storedContact.Value);
            Assert.Equal("Email", storedContact.ContactType.Name);
            Assert.Equal(relatedEmployee.Id, storedContact.EmployeeId);
            var storedContract = await context.Contracts
                .SingleAsync(item => item.Id == contract.Id, cancellationToken);
            Assert.Equal("/contracts/alex.pdf", storedContract.RelativePath);
            var storedEvent = await context.HREvents
                .Include(item => item.EventType)
                .Include(item => item.Documents)
                .SingleAsync(item => item.Id == hrEvent.Id, cancellationToken);
            Assert.Equal("Vacation", storedEvent.EventType.Name);
            Assert.Single(storedEvent.Documents);
            var storedDocument = await context.Documents
                .SingleAsync(item => item.Id == document.Id, cancellationToken);
            Assert.Equal(hrEvent.Id, storedDocument.HREventId);
            var storedSalary = await context.BaseSalaries
                .SingleAsync(item => item.Id == salary.Id, cancellationToken);
            Assert.Equal(2500m, storedSalary.Money);
            Assert.Equal(contract.Id, storedSalary.ContractId);
            Assert.Equal(relatedEmployee.Id, storedSalary.EmployeeId);

            var timesheetRepository = scope.ServiceProvider.GetRequiredService<ITimesheetRepository>();
            var timesheetStatusRepository = scope.ServiceProvider.GetRequiredService<ITimesheetStatusRepository>();
            var draftStatus = await timesheetStatusRepository.GetByNameAsync(
                TimesheetStatusCatalog.Draft,
                cancellationToken);
            Assert.NotNull(draftStatus);
            var weekStart = new DateTime(2026, 1, 5, 0, 0, 0, DateTimeKind.Utc);
            var timesheet = new Timesheet(admin.Id, weekStart, draftStatus);
            var entry = timesheet.AddEntry(weekStart.AddDays(1), 7.5m, "Development");
            await timesheetRepository.AddAsync(timesheet, cancellationToken);

            var fetchedById = await timesheetRepository.GetByIdAsync(timesheet.Id, cancellationToken);
            Assert.NotNull(fetchedById);
            Assert.Equal(TimesheetStatusCatalog.Draft, fetchedById.Status.Name);

            context.ChangeTracker.Clear();
            var detachedForUpdate = await timesheetRepository.GetByUserAndWeekReadOnlyAsync(
                admin.Id,
                weekStart,
                cancellationToken);
            Assert.NotNull(detachedForUpdate);
            await timesheetRepository.UpdateAsync(detachedForUpdate, cancellationToken);

            context.ChangeTracker.Clear();
            var storedTimesheet = await timesheetRepository.GetByUserAndWeekReadOnlyAsync(
                admin.Id,
                weekStart,
                cancellationToken);
            Assert.NotNull(storedTimesheet);
            Assert.Equal(TimesheetStatusCatalog.Draft, storedTimesheet.Status.Name);
            Assert.Equal("Development", Assert.Single(storedTimesheet.Entries).Description);
            Assert.Empty(context.ChangeTracker.Entries<Timesheet>());

            var submittedStatus = await timesheetStatusRepository.GetByNameAsync(
                TimesheetStatusCatalog.Submitted,
                cancellationToken);
            Assert.NotNull(submittedStatus);
            var trackedTimesheet = await timesheetRepository.GetByUserAndWeekAsync(
                admin.Id,
                weekStart,
                cancellationToken);
            Assert.NotNull(trackedTimesheet);
            trackedTimesheet.ChangeStatus(submittedStatus);
            await timesheetRepository.UpdateAsync(trackedTimesheet, cancellationToken);

            context.ChangeTracker.Clear();
            var submitted = Assert.Single(await timesheetRepository.GetSubmittedAsync(cancellationToken));
            Assert.Equal(admin.Email, submitted.UserName);
            Assert.Equal(timesheet.Id, submitted.Timesheet.Id);
            Assert.Equal(TimesheetStatusCatalog.Submitted, submitted.Timesheet.Status.Name);

            var trackedForDelete = await timesheetRepository.GetByUserAndWeekAsync(
                admin.Id,
                weekStart,
                cancellationToken);
            Assert.NotNull(trackedForDelete);
            Assert.True(trackedForDelete.RemoveEntry(entry.Id));
            await timesheetRepository.UpdateAsync(trackedForDelete, cancellationToken);
            context.ChangeTracker.Clear();
            var afterDelete = await timesheetRepository.GetByUserAndWeekReadOnlyAsync(
                admin.Id,
                weekStart,
                cancellationToken);
            Assert.NotNull(afterDelete);
            Assert.Empty(afterDelete.Entries);

            var accountStore = scope.ServiceProvider.GetRequiredService<IAccountStore>();
            var authLookups = scope.ServiceProvider.GetRequiredService<IAuthLookupRepository>();
            var googleProvider = await authLookups.GetIdentityProviderAsync(
                IdentityProviderCatalog.Google,
                cancellationToken);
            Assert.NotNull(googleProvider);
            var privacyConsent = await authLookups.GetConsentTypeAsync(
                ConsentTypeCatalog.PrivacyNotice,
                cancellationToken);
            Assert.NotNull(privacyConsent);
            Assert.Null(await authLookups.GetIdentityProviderAsync("Unknown", cancellationToken));
            Assert.Null(await authLookups.GetConsentTypeAsync("Unknown", cancellationToken));

            var adminExport = await accountStore.ExportAsync(admin.Id, cancellationToken);
            Assert.NotNull(adminExport);
            Assert.Equal("admin@example.com", adminExport.Email);
            Assert.Contains(PermissionCatalog.AdminRole, adminExport.Roles);
            Assert.Single(adminExport.Timesheets);

            var registration = await accountStore.CreateAccountAsync(
                "registered@example.com",
                "Registered User",
                "Registered123!",
                emailConfirmed: false,
                cancellationToken);
            Assert.True(registration.IsSuccess);
            var registeredId = registration.Value;
            Assert.True(await accountStore.EmailExistsAsync("registered@example.com", cancellationToken));
            var registered = await accountStore.FindByEmailOrUserNameAsync(
                "registered@example.com",
                cancellationToken);
            Assert.NotNull(registered);
            Assert.Equal("Registered User", registered.DisplayName);
            Assert.False(registered.EmailConfirmed);
            Assert.NotNull(await accountStore.FindByIdAsync(registeredId, cancellationToken));
            Assert.True(await accountStore.VerifyPasswordAsync(registeredId, "Registered123!", cancellationToken));
            Assert.False(await accountStore.VerifyPasswordAsync(registeredId, "wrong", cancellationToken));

            await accountStore.AssignRoleAsync(registeredId, PermissionCatalog.ProspectRole, cancellationToken);
            Assert.False(await accountStore.HasConsentAsync(
                registeredId,
                privacyConsent,
                PrivacyNoticeCatalog.CurrentVersion,
                cancellationToken));
            await accountStore.RecordConsentAsync(
                registeredId,
                privacyConsent,
                PrivacyNoticeCatalog.CurrentVersion,
                cancellationToken);
            Assert.True(await accountStore.HasConsentAsync(
                registeredId,
                privacyConsent,
                PrivacyNoticeCatalog.CurrentVersion,
                cancellationToken));
            Assert.False(await accountStore.HasPendingPasswordSetupAsync(registeredId, cancellationToken));
            await accountStore.AddPendingPasswordSetupAsync(registeredId, cancellationToken);
            Assert.True(await accountStore.HasPendingPasswordSetupAsync(registeredId, cancellationToken));
            await accountStore.LinkExternalIdentityAsync(
                registeredId,
                googleProvider,
                "external-subject",
                cancellationToken);
            Assert.Equal(
                registeredId,
                await accountStore.FindUserByExternalIdentityAsync(
                    googleProvider.Id,
                    "external-subject",
                    cancellationToken));

            var export = await accountStore.ExportAsync(registeredId, cancellationToken);
            Assert.NotNull(export);
            Assert.Equal(PermissionCatalog.ProspectRole, Assert.Single(export.Roles));
            Assert.Equal(PrivacyNoticeCatalog.CurrentVersion, Assert.Single(export.Consents).Version);
            Assert.Equal(IdentityProviderCatalog.Google, Assert.Single(export.ExternalIdentities).Provider);
            Assert.Empty(export.Timesheets);

            var setupToken = await accountStore.GeneratePasswordSetupTokenAsync(registeredId, cancellationToken);
            var badReset = await accountStore.ResetPasswordAsync(
                registeredId,
                "invalid-token",
                "Changed123!",
                cancellationToken);
            Assert.False(badReset.IsSuccess);
            var reset = await accountStore.ResetPasswordAsync(
                registeredId,
                setupToken,
                "Changed123!",
                cancellationToken);
            Assert.True(reset.IsSuccess);
            Assert.True(await accountStore.VerifyPasswordAsync(registeredId, "Changed123!", cancellationToken));
            await accountStore.ClearPendingPasswordSetupAsync(registeredId, cancellationToken);
            Assert.False(await accountStore.HasPendingPasswordSetupAsync(registeredId, cancellationToken));

            var duplicate = await accountStore.CreateAccountAsync(
                "registered@example.com",
                null,
                "Duplicate123!",
                emailConfirmed: true,
                cancellationToken);
            Assert.False(duplicate.IsSuccess);

            var passwordless = await accountStore.CreateAccountAsync(
                "external@example.com",
                null,
                password: null,
                emailConfirmed: true,
                cancellationToken);
            Assert.True(passwordless.IsSuccess);
            await Assert.ThrowsAsync<InvalidOperationException>(
                () => accountStore.AssignRoleAsync(passwordless.Value, "MissingRole", cancellationToken));
            await Assert.ThrowsAsync<InvalidOperationException>(
                () => accountStore.GeneratePasswordSetupTokenAsync(Guid.NewGuid(), cancellationToken));
            await Assert.ThrowsAsync<InvalidOperationException>(
                () => accountStore.ResetPasswordAsync(Guid.NewGuid(), "token", "Password1!", cancellationToken));

            Assert.True(await accountStore.DeleteAsync(registeredId, cancellationToken));
            Assert.False(await accountStore.DeleteAsync(registeredId, cancellationToken));
            Assert.Null(await accountStore.FindByIdAsync(registeredId, cancellationToken));
            Assert.Null(await accountStore.ExportAsync(registeredId, cancellationToken));
        }

        var defaultConfiguration = new ConfigurationBuilder().Build();
        await IdentitySeeder.SeedAsync(serviceProvider, defaultConfiguration, cancellationToken);
        using (var scope = serviceProvider.CreateScope())
        {
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var defaultAdmin = await userManager.FindByEmailAsync(SeedOptions.DefaultAdminEmail);
            Assert.NotNull(defaultAdmin);
            Assert.Equal(SeedOptions.DefaultAdminDisplayName, defaultAdmin.DisplayName);
            Assert.True(await userManager.IsInRoleAsync(defaultAdmin, PermissionCatalog.AdminRole));
        }

        using (var scope = serviceProvider.CreateScope())
        {
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            Assert.Null(await userManager.FindByEmailAsync(TestUserCatalog.Accounts[0].Email));
        }

        var testUsersConfiguration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Seed:TestUsers"] = "true"
            })
            .Build();
        await IdentitySeeder.SeedAsync(serviceProvider, testUsersConfiguration, cancellationToken);
        await IdentitySeeder.SeedAsync(serviceProvider, testUsersConfiguration, cancellationToken);
        using (var scope = serviceProvider.CreateScope())
        {
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var permissionService = scope.ServiceProvider.GetRequiredService<IPermissionService>();
            foreach (var account in TestUserCatalog.Accounts)
            {
                var user = await userManager.FindByEmailAsync(account.Email);
                Assert.NotNull(user);
                Assert.Equal(account.DisplayName, user.DisplayName);
                Assert.True(user.EmailConfirmed);
                Assert.True(await userManager.IsInRoleAsync(user, account.Role));
                Assert.True(await userManager.CheckPasswordAsync(user, account.Password));
                Assert.True(await permissionService.IsInGroupAsync(user.Id, account.Role, cancellationToken));
            }
        }

        await IdentitySeeder.SeedAsync(serviceProvider, (SeedOptions?)null, cancellationToken);
        await IdentitySeeder.SeedAsync(
            serviceProvider, new SeedOptions(" ", "Admin123!", "Ignored"), cancellationToken);
        var missingPassword = await Assert.ThrowsAsync<InvalidOperationException>(
            () => IdentitySeeder.SeedAsync(
                serviceProvider, new SeedOptions("nopassword@example.com", null, "No Password"), cancellationToken));
        Assert.Equal("Seed admin password is required to create the admin user.", missingPassword.Message);
        await IdentitySeeder.SeedAsync(
            serviceProvider, new SeedOptions("no-display@example.com", "Admin123!", null), cancellationToken);
        var invalidPassword = await Assert.ThrowsAsync<InvalidOperationException>(
            () => IdentitySeeder.SeedAsync(
                serviceProvider, new SeedOptions("badpassword@example.com", "x", "Bad"), cancellationToken));
        Assert.Contains("Failed to create seed admin user", invalidPassword.Message);
    }
}
