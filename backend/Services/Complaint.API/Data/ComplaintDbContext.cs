using Microsoft.EntityFrameworkCore;

namespace Complaint.API.Data;

public sealed class ComplaintDbContext : DbContext
{
    public ComplaintDbContext(DbContextOptions<ComplaintDbContext> options) : base(options) { }
}
