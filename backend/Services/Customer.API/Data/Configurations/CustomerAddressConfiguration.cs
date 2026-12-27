using Customer.API.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Customer.API.Data.Configurations;

public sealed class CustomerAddressConfiguration : IEntityTypeConfiguration<CustomerAddress>
{
    public void Configure(EntityTypeBuilder<CustomerAddress> builder)
    {
        builder.ToTable("CustomerAddresses");
        builder.HasKey(address => address.Id);
        builder.Property(address => address.AddressType).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(address => address.AddressLine1).HasMaxLength(200).IsRequired();
        builder.Property(address => address.AddressLine2).HasMaxLength(200);
        builder.Property(address => address.City).HasMaxLength(100).IsRequired();
        builder.Property(address => address.State).HasMaxLength(100).IsRequired();
        builder.Property(address => address.PostalCode).HasMaxLength(20).IsRequired();
        builder.Property(address => address.Country).HasMaxLength(100).IsRequired();
        builder.Property(address => address.CreatedAt).IsRequired();

        builder.HasIndex(address => address.CustomerId, "IX_CustomerAddresses_CustomerId");
        builder.HasIndex(address => address.CustomerId, "UX_CustomerAddresses_Primary")
            .IsUnique()
            .HasFilter("[IsPrimary] = 1");
        builder.HasOne(address => address.Customer)
            .WithMany(customer => customer.Addresses)
            .HasForeignKey(address => address.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
