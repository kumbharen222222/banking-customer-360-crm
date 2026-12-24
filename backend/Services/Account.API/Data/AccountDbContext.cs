using Account.API.Models;
using Microsoft.EntityFrameworkCore;

namespace Account.API.Data;

public class AccountDbContext : DbContext
{
    public AccountDbContext(DbContextOptions<AccountDbContext> options) : base(options)
    {
    }

    public DbSet<Models.Account> Accounts => Set<Models.Account>();
    public DbSet<Transaction> Transactions => Set<Transaction>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Models.Account>(entity =>
        {
            entity.HasIndex(a => a.AccountNumber).IsUnique();
            entity.HasIndex(a => a.CustomerId);
        });

        modelBuilder.Entity<Transaction>(entity =>
        {
            entity.HasIndex(t => t.ReferenceNumber).IsUnique();
            entity.HasIndex(t => t.TransactionDate);
            entity.HasOne(t => t.Account)
                  .WithMany(a => a.Transactions)
                  .HasForeignKey(t => t.AccountId)
                  .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
