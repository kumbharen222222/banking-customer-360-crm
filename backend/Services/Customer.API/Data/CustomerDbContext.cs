using Microsoft.EntityFrameworkCore;

namespace Customer.API.Data;

public sealed class CustomerDbContext : DbContext
{
    public CustomerDbContext(DbContextOptions<CustomerDbContext> options) : base(options) { }
}
