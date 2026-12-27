using Complaint.API.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Complaint.API.Data.Configurations;

public sealed class ComplaintHistoryConfiguration : IEntityTypeConfiguration<ComplaintHistory>
{
    public void Configure(EntityTypeBuilder<ComplaintHistory> builder)
    {
        builder.ToTable("ComplaintHistory");

        builder.HasKey(history => history.HistoryId);
        builder.Property(history => history.HistoryId)
            .ValueGeneratedNever();

        builder.Property(history => history.EventType)
            .HasConversion<string>()
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(history => history.OldValue)
            .HasMaxLength(1000);

        builder.Property(history => history.NewValue)
            .HasMaxLength(1000);

        builder.Property(history => history.Comment)
            .HasMaxLength(4000);

        builder.Property(history => history.ChangedBy)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(history => history.ChangedAtUtc)
            .HasConversion(UtcDateTimeOffsetConverter.Instance)
            .IsRequired();

        builder.HasIndex(history => new { history.ComplaintId, history.ChangedAtUtc });
    }
}
