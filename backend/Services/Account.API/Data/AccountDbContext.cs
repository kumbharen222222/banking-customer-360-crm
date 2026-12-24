using Microsoft.EntityFrameworkCore;

namespace Account.API.Data;

public sealed class AccountDbContext : DbContext
{
    public AccountDbContext(DbContextOptions<AccountDbContext> options) : base(options) { }
}
