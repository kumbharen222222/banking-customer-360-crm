using Identity.API.Interfaces;
using Identity.API.Models;
using Identity.API.Models.Enums;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Identity.API.Data.Seed;

public class AdminSeeder
{
    private readonly IdentityDbContext _context;
    private readonly IPasswordService _passwordService;
    private readonly IConfiguration _configuration;

    public AdminSeeder(
        IdentityDbContext context,
        IPasswordService passwordService,
        IConfiguration configuration)
    {
        _context = context;
        _passwordService = passwordService;
        _configuration = configuration;
    }

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        var adminExists = await _context.Employees
            .AnyAsync(e => e.Role == EmployeeRole.Admin, cancellationToken);

        if (adminExists)
            return;

        var adminConfig = _configuration.GetSection("AdminSeed");

        var password = adminConfig["Password"];

        if (string.IsNullOrWhiteSpace(password) ||
            password.Length < 12)
        {
            throw new InvalidOperationException(
                "Admin seed password must contain at least 12 characters.");
        }

        var employee = new Employee
        {
            Id = Guid.NewGuid(),
            EmployeeCode = (adminConfig["EmployeeCode"]
                ?? throw new InvalidOperationException("EmployeeCode missing.")).Trim().ToUpperInvariant(),

            FullName = adminConfig["FullName"]
                ?? throw new InvalidOperationException("FullName missing."),

            Email = (adminConfig["Email"]
                ?? throw new InvalidOperationException("Email missing.")).Trim().ToLowerInvariant(),

            Role = EmployeeRole.Admin,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        employee.PasswordHash =
            _passwordService.HashPassword(employee, password);

        await _context.Employees.AddAsync(employee, cancellationToken);

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is SqlException sqlException &&
                  sqlException.Number is 2601 or 2627)
        {
            if (await _context.Employees.AnyAsync(
                    e => e.Role == EmployeeRole.Admin,
                    cancellationToken))
            {
                return;
            }

            throw;
        }
    }
}