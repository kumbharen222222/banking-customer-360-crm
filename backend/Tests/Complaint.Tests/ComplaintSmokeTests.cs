using Complaint.API.Data;
using Microsoft.EntityFrameworkCore;

namespace Complaint.Tests;

public sealed class ComplaintSmokeTests
{
    [Fact]
    public void ComplaintDbContext_is_available_from_test_project()
    {
        var options = new DbContextOptionsBuilder<ComplaintDbContext>().Options;
        using var context = new ComplaintDbContext(options);
        Assert.NotNull(context);
    }
}
