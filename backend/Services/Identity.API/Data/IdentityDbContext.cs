using Microsoft.EntityFrameworkCore;

namespace Identity.API.Data;

public sealed class IdentityDbContext : DbContext
{
    public IdentityDbContext(DbContextOptions<IdentityDbContext> options) : base(options) { }
}
