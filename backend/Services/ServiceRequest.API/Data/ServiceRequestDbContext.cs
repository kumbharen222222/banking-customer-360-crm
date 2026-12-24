using Microsoft.EntityFrameworkCore;

namespace ServiceRequest.API.Data;

public sealed class ServiceRequestDbContext : DbContext
{
    public ServiceRequestDbContext(DbContextOptions<ServiceRequestDbContext> options) : base(options) { }
}
