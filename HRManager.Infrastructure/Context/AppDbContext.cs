using System.Linq.Expressions;
using HRManager.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace HRManager.Infrastructure.Context;

public class AppDbContext : DbContext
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

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Employee>(entity =>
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

        modelBuilder.Entity<Position>(entity =>
        {
            entity.ToTable("Positions");
            entity.HasKey(p => p.Id);
            entity.Property(p => p.Name).IsRequired();
            entity.Property(p => p.Description).IsRequired();
        });

        modelBuilder.Entity<Department>(entity =>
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

        modelBuilder.Entity<ContactType>(entity =>
        {
            entity.ToTable("ContactTypes");
            entity.HasKey(c => c.Id);
            entity.Property(c => c.Name).IsRequired();
        });

        modelBuilder.Entity<Contact>(entity =>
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

        modelBuilder.Entity<Contract>(entity =>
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

        modelBuilder.Entity<BaseSalary>(entity =>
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

        modelBuilder.Entity<HREventType>(entity =>
        {
            entity.ToTable("HREventTypes");
            entity.HasKey(t => t.Id);
            entity.Property(t => t.Name).IsRequired();
            entity.Property(t => t.Description).IsRequired();
            entity.Property(t => t.Color).IsRequired();
        });

        modelBuilder.Entity<HREvent>(entity =>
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

        modelBuilder.Entity<Document>(entity =>
        {
            entity.ToTable("Documents");
            entity.HasKey(d => d.Id);
            entity.Property(d => d.FullPath).IsRequired();

            entity.HasOne(d => d.HREvent)
                .WithMany(e => e.Documents)
                .HasForeignKey(d => d.HREventId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            if (!typeof(Entity).IsAssignableFrom(entityType.ClrType))
                continue;

            var parameter = Expression.Parameter(entityType.ClrType, "entity");
            var isDeleted = Expression.Property(parameter, nameof(Entity.IsDeleted));
            var filter = Expression.Lambda(Expression.Not(isDeleted), parameter);
            modelBuilder.Entity(entityType.ClrType).HasQueryFilter(filter);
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
