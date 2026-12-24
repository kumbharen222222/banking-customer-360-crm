using Microsoft.EntityFrameworkCore;
using ServiceRequest.API.Data;

namespace ServiceRequest.Tests;

public sealed class ServiceRequestSmokeTests
{
    [Fact]
    public void ServiceRequestDbContext_is_available_from_test_project()
    {
        var options = new DbContextOptionsBuilder<ServiceRequestDbContext>().Options;
        using var context = new ServiceRequestDbContext(options);
        Assert.NotNull(context);
    }
}
