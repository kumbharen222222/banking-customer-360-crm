using Customer.API.Data;
using Microsoft.EntityFrameworkCore;

namespace Customer.Tests;

public sealed class CustomerSmokeTests
{
    [Fact]
    public void CustomerDbContext_is_available_from_test_project()
    {
        var options = new DbContextOptionsBuilder<CustomerDbContext>().Options;
        using var context = new CustomerDbContext(options);
        Assert.NotNull(context);
    }
}
