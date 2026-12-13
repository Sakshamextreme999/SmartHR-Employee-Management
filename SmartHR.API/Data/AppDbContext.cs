
using Microsoft.EntityFrameworkCore;
using SmartHR.API.Models;

namespace SmartHR.API.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<Employee> Employees { get; set; }

    public DbSet<Department> Departments { get; set; }

    public DbSet<Admin> Admins { get; set; }

    public DbSet<OnboardingTask> OnboardingTasks { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Employee>().ToTable("employees");
        modelBuilder.Entity<Department>().ToTable("departments");
        modelBuilder.Entity<Admin>().ToTable("admins");
        modelBuilder.Entity<OnboardingTask>().ToTable("onboardingtasks");

        // ADMIN CONFIGURATION
        modelBuilder.Entity<Admin>(entity =>
        {
            entity.Property(a => a.Email)
                .HasMaxLength(256)
                .IsRequired();

            entity.HasIndex(a => a.Email).IsUnique();

            entity.Property(a => a.Role)
                .HasMaxLength(20)
                .HasDefaultValue(Roles.SuperAdmin)
                .IsRequired();

            entity.Property(a => a.FullName)
                .HasMaxLength(150);

            entity.Property(a => a.IsActive)
                .HasDefaultValue(true);

            entity.Property(a => a.TokenVersion)
                .HasDefaultValue(0);

            entity.Property(a => a.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP(6)");

            entity.HasOne(a => a.CreatedByAdmin)
                .WithMany()
                .HasForeignKey(a => a.CreatedByAdminId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        // EMPLOYEE CONFIGURATION
        modelBuilder.Entity<Employee>(entity =>
        {
            entity.Property(e => e.JobTitle)
                .HasMaxLength(120);

            entity.Property(e => e.EmploymentType)
                .HasMaxLength(30);

            entity.Property(e => e.HireDate)
                .HasColumnType("date");

            entity.Property(e => e.OnboardingStatus)
                .HasMaxLength(20)
                .HasDefaultValue("NotStarted")
                .IsRequired();

            entity.Property(e => e.Address)
                .HasMaxLength(300);

            entity.Property(e => e.EmergencyContactName)
                .HasMaxLength(150);

            entity.Property(e => e.EmergencyContactPhone)
                .HasMaxLength(30);

            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP(6)");

            // HR ownership relationship
            entity.HasOne(e => e.HrAdmin)
                .WithMany()
                .HasForeignKey(e => e.HrAdminId)
                .OnDelete(DeleteBehavior.Restrict);

            // Manager relationship
            entity.HasOne(e => e.Manager)
                .WithMany(e => e.DirectReports)
                .HasForeignKey(e => e.ManagerId)
                .OnDelete(DeleteBehavior.SetNull);

            // Department relationship
            // Explicitly map both navigation properties.
            // Prevent department deletion from deleting employees.
            entity.HasOne(e => e.Department)
                .WithMany(d => d.Employees)
                .HasForeignKey(e => e.DepartmentId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // DEPARTMENT CONFIGURATION
        modelBuilder.Entity<Department>(entity =>
        {
            entity.Property(d => d.DepartmentName)
                .HasMaxLength(100)
                .IsRequired();
        });

        // ONBOARDING TASK CONFIGURATION
        modelBuilder.Entity<OnboardingTask>(entity =>
        {
            entity.Property(t => t.Title)
                .HasMaxLength(150)
                .IsRequired();

            entity.Property(t => t.Category)
                .HasMaxLength(50)
                .IsRequired();

            entity.Property(t => t.IsMandatory)
                .HasDefaultValue(false);

            entity.Property(t => t.Notes)
                .HasMaxLength(500);

            entity.Property(t => t.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP(6)");

            // Employee onboarding tasks
            entity.HasOne(t => t.Employee)
                .WithMany(e => e.OnboardingTasks)
                .HasForeignKey(t => t.EmployeeId)
                .OnDelete(DeleteBehavior.Cascade);

            // Verification admin relationship
            entity.HasOne(t => t.VerifiedByAdmin)
                .WithMany()
                .HasForeignKey(t => t.VerifiedByAdminId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
