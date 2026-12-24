using Complaint.API.Models;
using ComplaintEntity = Complaint.API.Models.Complaint;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Complaint.API.Data.Configurations;

public sealed class ComplaintConfiguration : IEntityTypeConfiguration<ComplaintEntity>
{
    public void Configure(EntityTypeBuilder<ComplaintEntity> builder)
    {
        builder.ToTable("Complaints");

        builder.HasKey(complaint => complaint.ComplaintId);
        builder.Property(complaint => complaint.ComplaintId)
            .ValueGeneratedNever();

        builder.Property(complaint => complaint.CustomerId)
            .IsRequired();

        builder.Property(complaint => complaint.CustomerDisplayName)
            .HasMaxLength(400);

        builder.Property(complaint => complaint.Title)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(complaint => complaint.Description)
            .IsRequired()
            .HasMaxLength(4000);

        builder.Property(complaint => complaint.Priority)
            .HasConversion<string>()
            .HasMaxLength(16)
            .IsRequired();

        builder.Property(complaint => complaint.Status)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(complaint => complaint.AssignedTo)
            .HasMaxLength(200);

        builder.Property(complaint => complaint.ResolutionDetails)
            .HasMaxLength(4000);

        builder.Property(complaint => complaint.CreatedAtUtc)
            .HasConversion(UtcDateTimeOffsetConverter.Instance)
            .IsRequired();

        builder.Property(complaint => complaint.UpdatedAtUtc)
            .HasConversion(UtcDateTimeOffsetConverter.Instance)
            .IsRequired();

        builder.Property(complaint => complaint.SlaDueAtUtc)
            .HasConversion(UtcDateTimeOffsetConverter.Instance)
            .IsRequired();

        builder.Property(complaint => complaint.ResolvedAtUtc)
            .HasConversion(UtcDateTimeOffsetConverter.Instance);

        builder.Property(complaint => complaint.ClosedAtUtc)
            .HasConversion(UtcDateTimeOffsetConverter.Instance);

        builder.HasOne(complaint => complaint.Category)
            .WithMany()
            .HasForeignKey(complaint => complaint.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(complaint => complaint.History)
            .WithOne(history => history.Complaint)
            .HasForeignKey(history => history.ComplaintId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(complaint => new { complaint.CustomerId, complaint.CreatedAtUtc });
        builder.HasIndex(complaint => new { complaint.Status, complaint.SlaDueAtUtc });
        builder.HasIndex(complaint => complaint.AssignedTo);
    }
}
