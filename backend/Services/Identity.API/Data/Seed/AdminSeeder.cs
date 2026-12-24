using Identity.API.Interfaces;
using Identity.API.Models;
using Identity.API.Models.Enums;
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

    public async Task SeedAsync()
    {
        var adminExists = await _context.Employees
            .AnyAsync(e => e.Role == EmployeeRole.Admin);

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
            EmployeeCode = adminConfig["EmployeeCode"]
                ?? throw new InvalidOperationException("EmployeeCode missing."),

            FullName = adminConfig["FullName"]
                ?? throw new InvalidOperationException("FullName missing."),

            Email = adminConfig["Email"]
                ?? throw new InvalidOperationException("Email missing."),

            Role = EmployeeRole.Admin,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        employee.PasswordHash =
            _passwordService.HashPassword(employee, password);

        await _context.Employees.AddAsync(employee);

        await _context.SaveChangesAsync();
    }
}