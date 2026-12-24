using Identity.API.Data;
using Microsoft.EntityFrameworkCore;

namespace Identity.Tests;

public sealed class IdentitySmokeTests
{
    [Fact]
    public void IdentityDbContext_is_available_from_test_project()
    {
        var options = new DbContextOptionsBuilder<IdentityDbContext>().Options;
        using var context = new IdentityDbContext(options);
        Assert.NotNull(context);
    }
}
