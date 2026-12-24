using Customer.API.Models;
using Customer.API.Models.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using CustomerEntity = global::Customer.API.Models.Customer;

namespace Customer.API.Data.Configurations;

public sealed class CustomerConfiguration : IEntityTypeConfiguration<CustomerEntity>
{
    public void Configure(EntityTypeBuilder<CustomerEntity> builder)
    {
        builder.ToTable("Customers");
        builder.HasKey(customer => customer.Id);

        builder.Property(customer => customer.CustomerNumber)
            .HasMaxLength(40)
            .IsRequired();
        builder.HasIndex(customer => customer.CustomerNumber).IsUnique();

        builder.Property(customer => customer.FirstName).HasMaxLength(100).IsRequired();
        builder.Property(customer => customer.LastName).HasMaxLength(100).IsRequired();
        builder.Property(customer => customer.Email).HasMaxLength(256).IsRequired();
        builder.Property(customer => customer.PhoneNumber).HasMaxLength(16).IsRequired();
        builder.Property(customer => customer.DateOfBirth).HasColumnType("date").IsRequired();
        builder.Property(customer => customer.Status)
            .HasConversion<string>()
            .HasMaxLength(20)
            .HasDefaultValue(CustomerStatus.Active)
            .IsRequired();
        builder.Property(customer => customer.CreatedAt).IsRequired();
        builder.Property(customer => customer.CreatedByEmployeeId).IsRequired();

        builder.HasIndex(customer => new { customer.LastName, customer.FirstName });
        builder.HasIndex(customer => customer.Email);
        builder.HasIndex(customer => customer.PhoneNumber);
    }
}
