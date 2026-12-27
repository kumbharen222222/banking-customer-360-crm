using Customer.API.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Customer.API.Data.Configurations;

public sealed class CustomerRelationshipConfiguration : IEntityTypeConfiguration<CustomerRelationship>
{
    public void Configure(EntityTypeBuilder<CustomerRelationship> builder)
    {
        builder.ToTable("CustomerRelationships", table =>
            table.HasCheckConstraint(
                "CK_CustomerRelationships_ActiveEndedAt",
                "([IsActive] = 1 AND [EndedAt] IS NULL) OR ([IsActive] = 0 AND [EndedAt] IS NOT NULL)"));
        builder.HasKey(relationship => relationship.Id);
        builder.Property(relationship => relationship.AssignedAt).IsRequired();
        builder.Property(relationship => relationship.AssignedByEmployeeId).IsRequired();
        builder.Property(relationship => relationship.RelationshipManagerId).IsRequired();

        builder.HasIndex(relationship => relationship.CustomerId, "IX_CustomerRelationships_CustomerId");
        builder.HasIndex(relationship => relationship.RelationshipManagerId);
        builder.HasIndex(relationship => relationship.CustomerId, "UX_CustomerRelationships_ActiveCustomer")
            .IsUnique()
            .HasFilter("[IsActive] = 1");
        builder.HasOne(relationship => relationship.Customer)
            .WithMany(customer => customer.Relationships)
            .HasForeignKey(relationship => relationship.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
