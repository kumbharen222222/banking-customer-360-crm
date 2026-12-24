using Microsoft.EntityFrameworkCore;
using ServiceRequest.API.Models;

namespace ServiceRequest.API.Data;

public sealed class ServiceRequestDbContext : DbContext
{
    public ServiceRequestDbContext(DbContextOptions<ServiceRequestDbContext> options) : base(options) { }

    public DbSet<Models.ServiceRequest> ServiceRequests => Set<Models.ServiceRequest>();

    public DbSet<RequestApproval> RequestApprovals => Set<RequestApproval>();

    public DbSet<RequestStatusHistory> RequestStatusHistory => Set<RequestStatusHistory>();

    public DbSet<Communication> Communications => Set<Communication>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Models.ServiceRequest>()
            .HasIndex(request => request.RequestNumber)
            .IsUnique();
        modelBuilder.Entity<Models.ServiceRequest>()
            .Property(request => request.RequestNumber)
            .HasMaxLength(30);
        modelBuilder.Entity<Models.ServiceRequest>()
            .Property(request => request.Description)
            .HasMaxLength(500);
        modelBuilder.Entity<Models.ServiceRequest>()
            .HasMany(request => request.Approvals)
            .WithOne(approval => approval.ServiceRequest)
            .HasForeignKey(approval => approval.ServiceRequestId);
        modelBuilder.Entity<Models.ServiceRequest>()
            .HasMany(request => request.StatusHistory)
            .WithOne(history => history.ServiceRequest)
            .HasForeignKey(history => history.ServiceRequestId);
        modelBuilder.Entity<Models.ServiceRequest>()
            .HasMany(request => request.Communications)
            .WithOne(communication => communication.ServiceRequest)
            .HasForeignKey(communication => communication.ServiceRequestId);
    }
}
