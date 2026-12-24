using Microsoft.EntityFrameworkCore;
using ServiceRequest.API.Models;

namespace ServiceRequest.API.Data;

public class ServiceRequestDbContext : DbContext
{
    public ServiceRequestDbContext(DbContextOptions<ServiceRequestDbContext> options)
        : base(options)
    {
    }

    public DbSet<Models.ServiceRequest> ServiceRequests => Set<Models.ServiceRequest>();
    public DbSet<RequestApproval> RequestApprovals => Set<RequestApproval>();
    public DbSet<RequestStatusHistory> RequestStatusHistory => Set<RequestStatusHistory>();
    public DbSet<Communication> Communications => Set<Communication>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Models.ServiceRequest>()
            .HasIndex(x => x.RequestNumber)
            .IsUnique();

        modelBuilder.Entity<Models.ServiceRequest>()
            .Property(x => x.RequestNumber)
            .HasMaxLength(30);

        modelBuilder.Entity<Models.ServiceRequest>()
            .Property(x => x.Description)
            .HasMaxLength(500);

        modelBuilder.Entity<Models.ServiceRequest>()
            .HasMany(x => x.Approvals)
            .WithOne(x => x.ServiceRequest)
            .HasForeignKey(x => x.ServiceRequestId);

        modelBuilder.Entity<Models.ServiceRequest>()
            .HasMany(x => x.StatusHistory)
            .WithOne(x => x.ServiceRequest)
            .HasForeignKey(x => x.ServiceRequestId);

        modelBuilder.Entity<Models.ServiceRequest>()
            .HasMany(x => x.Communications)
            .WithOne(x => x.ServiceRequest)
            .HasForeignKey(x => x.ServiceRequestId);
    }
}