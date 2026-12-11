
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

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Employee>().ToTable("employees");
        modelBuilder.Entity<Department>().ToTable("departments");
        modelBuilder.Entity<Admin>().ToTable("admins");
    }
}
