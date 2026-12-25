using System.Linq.Expressions;
using HRManager.Domain.Entities;
using HRManager.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace HRManager.Infrastructure.Context;

public class AppDbContext : IdentityDbContext<ApplicationUser, ApplicationRole, Guid>
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<Position> Positions { get; set; } = null!;
    public DbSet<Employee> Employees { get; set; } = null!;
    public DbSet<Department> Departments { get; set; } = null!;
    public DbSet<ContactType> ContactTypes { get; set; } = null!;
    public DbSet<Contact> Contacts { get; set; } = null!;
    public DbSet<Contract> Contracts { get; set; } = null!;
    public DbSet<HREventType> HREventTypes { get; set; } = null!;
    public DbSet<HREvent> HREvents { get; set; } = null!;
    public DbSet<Document> Documents { get; set; } = null!;
    public DbSet<BaseSalary> BaseSalaries { get; set; } = null!;
    public DbSet<Permission> Permissions { get; set; } = null!;
    public DbSet<PermissionAction> PermissionActions { get; set; } = null!;
    public DbSet<RolePermission> RolePermissions { get; set; } = null!;
    public DbSet<AuditOutcome> AuditOutcomes { get; set; } = null!;
    public DbSet<AuditLog> AuditLogs { get; set; } = null!;
    public DbSet<TimesheetStatus> TimesheetStatuses { get; set; } = null!;
    public DbSet<Timesheet> Timesheets { get; set; } = null!;
    public DbSet<TimesheetEntry> TimesheetEntries { get; set; } = null!;
    public DbSet<IdentityProvider> IdentityProviders { get; set; } = null!;
    public DbSet<ConsentType> ConsentTypes { get; set; } = null!;
    public DbSet<ExternalIdentity> ExternalIdentities { get; set; } = null!;
    public DbSet<UserConsent> UserConsents { get; set; } = null!;
    public DbSet<PendingPasswordSetup> PendingPasswordSetups { get; set; } = null!;
    public DbSet<JobRequestStatus> JobRequestStatuses { get; set; } = null!;
    public DbSet<JobRequest> JobRequests { get; set; } = null!;
    public DbSet<PositionQuestion> PositionQuestions { get; set; } = null!;
    public DbSet<PositionApplicationStatus> PositionApplicationStatuses { get; set; } = null!;
    public DbSet<PositionApplication> PositionApplications { get; set; } = null!;
    public DbSet<PositionApplicationAnswer> PositionApplicationAnswers { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Employee>(entity =>
        {
            entity.ToTable("Employees");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).IsRequired();

            entity.HasOne(e => e.Position)
                .WithMany(p => p.Employees)
                .HasForeignKey(e => e.PositionId)
                .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(e => e.Department)
                .WithMany(d => d.Employees)
                .HasForeignKey(e => e.DepartmentId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<Position>(entity =>
        {
            entity.ToTable("Positions");
            entity.HasKey(p => p.Id);
            entity.Property(p => p.Name).IsRequired();
            entity.Property(p => p.Description).IsRequired();
        });

        builder.Entity<PositionQuestion>(entity =>
        {
            entity.ToTable("PositionQuestions");
            entity.HasKey(question => question.Id);
            entity.Property(question => question.Prompt).IsRequired();
            entity.HasIndex(question => new { question.PositionId, question.DisplayOrder });

            entity.HasOne<Position>()
                .WithMany()
                .HasForeignKey(question => question.PositionId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<JobRequestStatus>(entity =>
        {
            entity.ToTable("JobRequestStatuses");
            entity.HasKey(status => status.Id);
            entity.Property(status => status.Name).IsRequired();
            entity.HasIndex(status => status.Name).IsUnique();
        });

        builder.Entity<JobRequest>(entity =>
        {
            entity.ToTable("JobRequests");
            entity.HasKey(request => request.Id);
            entity.Property(request => request.Title).IsRequired();
            entity.Property(request => request.Description).IsRequired();
            entity.Property(request => request.Justification).IsRequired();
            entity.HasIndex(request => request.StatusId);

            entity.HasOne(request => request.Status)
                .WithMany()
                .HasForeignKey(request => request.StatusId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(request => request.RequestedById)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<PositionApplicationStatus>(entity =>
        {
            entity.ToTable("PositionApplicationStatuses");
            entity.HasKey(status => status.Id);
            entity.Property(status => status.Name).IsRequired();
            entity.HasIndex(status => status.Name).IsUnique();
        });

        builder.Entity<PositionApplication>(entity =>
        {
            entity.ToTable("PositionApplications");
            entity.HasKey(application => application.Id);
            entity.Property(application => application.CandidateName).IsRequired();
            entity.Property(application => application.Email).IsRequired();
            entity.Property(application => application.Phone).IsRequired();
            entity.HasIndex(application => new { application.PositionId, application.CreatedAtUtc });

            entity.HasOne<Position>()
                .WithMany()
                .HasForeignKey(application => application.PositionId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(application => application.Status)
                .WithMany()
                .HasForeignKey(application => application.StatusId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<PositionApplicationAnswer>(entity =>
        {
            entity.ToTable("PositionApplicationAnswers");
            entity.HasKey(answer => answer.Id);
            entity.Property(answer => answer.QuestionPrompt).IsRequired();
            entity.Property(answer => answer.AnswerText).IsRequired();
            entity.HasIndex(answer => new { answer.PositionApplicationId, answer.PositionQuestionId }).IsUnique();

            entity.HasOne(answer => answer.PositionApplication)
                .WithMany(application => application.Answers)
                .HasForeignKey(answer => answer.PositionApplicationId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne<PositionQuestion>()
                .WithMany()
                .HasForeignKey(answer => answer.PositionQuestionId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Department>(entity =>
        {
            entity.ToTable("Departments");
            entity.HasKey(d => d.Id);
            entity.Property(d => d.Name).IsRequired();
            entity.Property(d => d.Description).IsRequired();

            entity.HasOne(d => d.HeadOfDepartment)
                .WithOne()
                .HasForeignKey<Department>(d => d.HeadOfDepartmentId)
                .OnDelete(DeleteBehavior.NoAction);
        });

        builder.Entity<ContactType>(entity =>
        {
            entity.ToTable("ContactTypes");
            entity.HasKey(c => c.Id);
            entity.Property(c => c.Name).IsRequired();
        });

        builder.Entity<Contact>(entity =>
        {
            entity.ToTable("Contacts");
            entity.HasKey(c => c.Id);
            entity.Property(c => c.Value).IsRequired();

            entity.HasOne(c => c.ContactType)
                .WithMany()
                .HasForeignKey(c => c.ContactTypeId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(c => c.Employee)
                .WithMany(e => e.Contacts)
                .HasForeignKey(c => c.EmployeeId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Contract>(entity =>
        {
            entity.ToTable("Contracts");
            entity.HasKey(c => c.Id);
            entity.Property(c => c.RelativePath).IsRequired();
            entity.Property(c => c.MimeType).IsRequired();

            entity.HasOne(c => c.Employee)
                .WithMany(e => e.Contracts)
                .HasForeignKey(c => c.EmployeeId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<BaseSalary>(entity =>
        {
            entity.ToTable("BaseSalaries");
            entity.HasKey(b => b.Id);
            entity.Property(b => b.Money).HasPrecision(18, 2);

            entity.HasOne(b => b.Employee)
                .WithOne(e => e.BaseSalary)
                .HasForeignKey<BaseSalary>(b => b.EmployeeId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(b => b.Contract)
                .WithMany()
                .HasForeignKey(b => b.ContractId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<HREventType>(entity =>
        {
            entity.ToTable("HREventTypes");
            entity.HasKey(t => t.Id);
            entity.Property(t => t.Name).IsRequired();
            entity.Property(t => t.Description).IsRequired();
            entity.Property(t => t.Color).IsRequired();
        });

        builder.Entity<HREvent>(entity =>
        {
            entity.ToTable("HREvents");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Money).HasPrecision(18, 2);

            entity.HasOne(e => e.EventType)
                .WithMany(t => t.Events)
                .HasForeignKey(e => e.EventTypeId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.Employee)
                .WithMany(e => e.Events)
                .HasForeignKey(e => e.EmployeeId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Document>(entity =>
        {
            entity.ToTable("Documents");
            entity.HasKey(d => d.Id);
            entity.Property(d => d.FullPath).IsRequired();

            entity.HasOne(d => d.HREvent)
                .WithMany(e => e.Documents)
                .HasForeignKey(d => d.HREventId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<PermissionAction>(entity =>
        {
            entity.ToTable("PermissionActions");
            entity.HasKey(action => action.Id);
            entity.Property(action => action.Name).IsRequired();
            entity.HasIndex(action => action.Name).IsUnique();
        });

        builder.Entity<Permission>(entity =>
        {
            entity.ToTable("Permissions");
            entity.HasKey(permission => permission.Id);
            entity.Property(permission => permission.Key).IsRequired();
            entity.Property(permission => permission.Resource).IsRequired();
            entity.Property(permission => permission.Description).IsRequired();
            entity.HasIndex(permission => permission.Key).IsUnique();

            entity.HasOne(permission => permission.Action)
                .WithMany()
                .HasForeignKey(permission => permission.ActionId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<RolePermission>(entity =>
        {
            entity.ToTable("RolePermissions");
            entity.HasKey(rolePermission => rolePermission.Id);
            entity.HasIndex(rolePermission => new { rolePermission.RoleId, rolePermission.PermissionId }).IsUnique();

            entity.HasOne(rolePermission => rolePermission.Permission)
                .WithMany()
                .HasForeignKey(rolePermission => rolePermission.PermissionId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne<ApplicationRole>()
                .WithMany()
                .HasForeignKey(rolePermission => rolePermission.RoleId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<AuditOutcome>(entity =>
        {
            entity.ToTable("AuditOutcomes");
            entity.HasKey(outcome => outcome.Id);
            entity.Property(outcome => outcome.Name).IsRequired();
            entity.HasIndex(outcome => outcome.Name).IsUnique();
        });

        builder.Entity<AuditLog>(entity =>
        {
            entity.ToTable("AuditLogs");
            entity.HasKey(auditLog => auditLog.Id);
            entity.Property(auditLog => auditLog.Action).IsRequired();
            entity.Property(auditLog => auditLog.EntityType).IsRequired();
            entity.HasIndex(auditLog => auditLog.CreatedAtUtc);

            entity.HasOne(auditLog => auditLog.Outcome)
                .WithMany()
                .HasForeignKey(auditLog => auditLog.OutcomeId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<TimesheetStatus>(entity =>
        {
            entity.ToTable("TimesheetStatuses");
            entity.HasKey(status => status.Id);
            entity.Property(status => status.Name).IsRequired();
            entity.HasIndex(status => status.Name).IsUnique();
        });

        builder.Entity<Timesheet>(entity =>
        {
            entity.ToTable("Timesheets");
            entity.HasKey(timesheet => timesheet.Id);
            entity.HasIndex(timesheet => new { timesheet.UserId, timesheet.WeekStartDate }).IsUnique();

            entity.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(timesheet => timesheet.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(timesheet => timesheet.Status)
                .WithMany()
                .HasForeignKey(timesheet => timesheet.StatusId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasMany(timesheet => timesheet.Entries)
                .WithOne(entry => entry.Timesheet)
                .HasForeignKey(entry => entry.TimesheetId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<TimesheetEntry>(entity =>
        {
            entity.ToTable("TimesheetEntries");
            entity.HasKey(entry => entry.Id);
            entity.Property(entry => entry.Description).IsRequired();
            entity.Property(entry => entry.Hours).HasPrecision(5, 2);
        });

        builder.Entity<IdentityProvider>(entity =>
        {
            entity.ToTable("IdentityProviders");
            entity.HasKey(provider => provider.Id);
            entity.Property(provider => provider.Name).IsRequired();
            entity.HasIndex(provider => provider.Name).IsUnique();
        });

        builder.Entity<ConsentType>(entity =>
        {
            entity.ToTable("ConsentTypes");
            entity.HasKey(consentType => consentType.Id);
            entity.Property(consentType => consentType.Name).IsRequired();
            entity.HasIndex(consentType => consentType.Name).IsUnique();
        });

        builder.Entity<ExternalIdentity>(entity =>
        {
            entity.ToTable("ExternalIdentities");
            entity.HasKey(identity => identity.Id);
            entity.Property(identity => identity.Subject).IsRequired();
            entity.HasIndex(identity => new { identity.ProviderId, identity.Subject }).IsUnique();

            entity.HasOne(identity => identity.Provider)
                .WithMany()
                .HasForeignKey(identity => identity.ProviderId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(identity => identity.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<UserConsent>(entity =>
        {
            entity.ToTable("UserConsents");
            entity.HasKey(consent => consent.Id);
            entity.Property(consent => consent.PrivacyNoticeVersion).IsRequired();
            entity.HasIndex(consent => new { consent.UserId, consent.ConsentTypeId });

            entity.HasOne(consent => consent.ConsentType)
                .WithMany()
                .HasForeignKey(consent => consent.ConsentTypeId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(consent => consent.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<PendingPasswordSetup>(entity =>
        {
            entity.ToTable("PendingPasswordSetups");
            entity.HasKey(setup => setup.Id);
            entity.HasIndex(setup => setup.UserId).IsUnique();

            entity.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(setup => setup.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        foreach (var entityType in builder.Model.GetEntityTypes())
        {
            if (!typeof(Entity).IsAssignableFrom(entityType.ClrType))
                continue;

            var parameter = Expression.Parameter(entityType.ClrType, "entity");
            var isDeleted = Expression.Property(parameter, nameof(Entity.IsDeleted));
            var filter = Expression.Lambda(Expression.Not(isDeleted), parameter);
            builder.Entity(entityType.ClrType).HasQueryFilter(filter);
        }
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        ApplyAuditAndSoftDelete();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(
        bool acceptAllChangesOnSuccess,
        CancellationToken cancellationToken = default)
    {
        ApplyAuditAndSoftDelete();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    private void ApplyAuditAndSoftDelete()
    {
        var utcNow = DateTime.UtcNow;

        foreach (var entry in ChangeTracker.Entries<Entity>())
        {
            switch (entry.State)
            {
                case EntityState.Added:
                    if (entry.Entity.CreatedAtUtc == default)
                        entry.Entity.MarkCreated(utcNow);
                    break;
                case EntityState.Modified:
                    entry.Entity.MarkUpdated(utcNow);
                    break;
                case EntityState.Deleted:
                    entry.State = EntityState.Modified;
                    entry.Entity.SoftDelete(utcNow);
                    break;
            }
        }
    }
}
