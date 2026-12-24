using Identity.API.Data;
using Identity.API.DTOs.Employees;
using Identity.API.Exceptions;
using Identity.API.Interfaces;
using Identity.API.Models;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Identity.API.Services;

public class EmployeeService : IEmployeeService
{
    private readonly IdentityDbContext _context;
    private readonly IPasswordService _passwordService;

    public EmployeeService(
        IdentityDbContext context,
        IPasswordService passwordService)
    {
        _context = context;
        _passwordService = passwordService;
    }

    public async Task<EmployeeResponse> CreateAsync(
        CreateEmployeeRequest request,
        CancellationToken cancellationToken = default)
    {
        var email = request.Email
            .Trim()
            .ToLowerInvariant();

        var employeeCode = request.EmployeeCode
            .Trim()
            .ToUpperInvariant();

        var emailExists = await _context.Employees
            .AnyAsync(
                e => e.Email == email,
                cancellationToken);

        if (emailExists)
        {
            throw new ConflictException(
                "An employee with this email already exists.");
        }

        var codeExists = await _context.Employees
            .AnyAsync(
                e => e.EmployeeCode == employeeCode,
                cancellationToken);

        if (codeExists)
        {
            throw new ConflictException(
                "An employee with this code already exists.");
        }

        var employee = new Employee
        {
            Id = Guid.NewGuid(),
            EmployeeCode = employeeCode,
            FullName = request.FullName.Trim(),
            Email = email,
            Role = request.Role!.Value,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        employee.PasswordHash = _passwordService.HashPassword(
            employee,
            request.Password);

        _context.Employees.Add(employee);

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex)
            when (ex.InnerException is SqlException sqlException
                  && sqlException.Number is 2601 or 2627)
        {
            throw new ConflictException(
                "Employee email or code already exists.");
        }

        return MapToResponse(employee);
    }

    private static EmployeeResponse MapToResponse(
        Employee employee)
    {
        return new EmployeeResponse
        {
            Id = employee.Id,
            EmployeeCode = employee.EmployeeCode,
            FullName = employee.FullName,
            Email = employee.Email,
            Role = employee.Role,
            IsActive = employee.IsActive
        };
    }
}