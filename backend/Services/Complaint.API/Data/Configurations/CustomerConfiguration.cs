using Complaint.API.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Complaint.API.Data.Configurations;

public sealed class CustomerConfiguration : IEntityTypeConfiguration<Customer>
{
    public void Configure(EntityTypeBuilder<Customer> builder)
    {
        builder.ToTable("Customers");

        builder.HasKey(customer => customer.CustomerId);
        builder.Property(customer => customer.CustomerId)
            .ValueGeneratedNever();

        builder.Property(customer => customer.DisplayName)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(customer => customer.IsActive)
            .IsRequired();

        builder.Property(customer => customer.UpdatedAtUtc)
            .IsRequired()
            .HasColumnType("datetime2");

        builder.HasIndex(customer => customer.DisplayName);
    }
}
