using Microsoft.EntityFrameworkCore;
using Customer.API.Models;
using CustomerEntity = global::Customer.API.Models.Customer;

namespace Customer.API.Data;

public sealed class CustomerDbContext : DbContext
{
    public CustomerDbContext(DbContextOptions<CustomerDbContext> options) : base(options) { }

    public DbSet<CustomerEntity> Customers => Set<CustomerEntity>();

    public DbSet<CustomerAddress> CustomerAddresses => Set<CustomerAddress>();

    public DbSet<CustomerRelationship> CustomerRelationships => Set<CustomerRelationship>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(CustomerDbContext).Assembly);
    }

    public async Task AcquireCustomerLockAsync(Guid customerId, CancellationToken cancellationToken)
    {
        var resource = $"Customer:{customerId:D}";
        await Database.ExecuteSqlInterpolatedAsync(
            $"""
            DECLARE @lockResult int;
            EXEC @lockResult = sys.sp_getapplock
                @Resource = {resource},
                @LockMode = 'Exclusive',
                @LockOwner = 'Transaction',
                @LockTimeout = 10000;
            IF @lockResult < 0
                THROW 51000, 'Could not acquire the customer state lock.', 1;
            """,
            cancellationToken);
    }
}
