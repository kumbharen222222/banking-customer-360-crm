using Complaint.API.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Complaint.API.Data.Configurations;

public sealed class ComplaintCategoryConfiguration : IEntityTypeConfiguration<ComplaintCategory>
{
    private static readonly Guid TransactionCategoryId = Guid.Parse("d28d147c-e72b-4eed-8c28-6b38d27ba8df");

    public void Configure(EntityTypeBuilder<ComplaintCategory> builder)
    {
        builder.ToTable("ComplaintCategories");

        builder.HasKey(category => category.CategoryId);
        builder.Property(category => category.CategoryId)
            .ValueGeneratedNever();

        builder.Property(category => category.CategoryName)
            .IsRequired()
            .HasMaxLength(100)
            .UseCollation("NOCASE");

        builder.Property(category => category.IsActive)
            .IsRequired();

        builder.HasIndex(category => category.CategoryName)
            .IsUnique();

        builder.HasData(new ComplaintCategory
        {
            CategoryId = TransactionCategoryId,
            CategoryName = "Transaction",
            IsActive = true
        });
    }
}
