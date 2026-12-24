using Account.API.Data;
using Microsoft.EntityFrameworkCore;

namespace Account.Tests;

public sealed class AccountSmokeTests
{
    [Fact]
    public void AccountDbContext_is_available_from_test_project()
    {
        var options = new DbContextOptionsBuilder<AccountDbContext>().Options;
        using var context = new AccountDbContext(options);
        Assert.NotNull(context);
    }
}
