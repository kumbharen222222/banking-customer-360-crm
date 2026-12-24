using Identity.API.Data;
using Identity.API.DTOs.Employees;
using Identity.API.Exceptions;
using Identity.API.Interfaces;
using Identity.API.Models;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Identity.API.DTOs.Common;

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
    public async Task<PagedResponse<EmployeeResponse>> GetAllAsync(
    EmployeeQueryParameters parameters,
    CancellationToken cancellationToken = default)
{
    var query = _context.Employees
        .AsNoTracking()
        .AsQueryable();

    // Search
    if (!string.IsNullOrWhiteSpace(parameters.Search))
    {
        var search = parameters.Search.Trim();

        query = query.Where(e =>
            e.FullName.Contains(search) ||
            e.Email.Contains(search) ||
            e.EmployeeCode.Contains(search));
    }

    // Role filter
    if (parameters.Role.HasValue)
    {
        query = query.Where(e =>
            e.Role == parameters.Role.Value);
    }

    // Active status filter
    if (parameters.IsActive.HasValue)
    {
        query = query.Where(e =>
            e.IsActive == parameters.IsActive.Value);
    }

    // Count filtered records
    var totalCount = await query.CountAsync(
        cancellationToken);

    // Sorting, pagination and projection
    var employees = await query
        .OrderByDescending(e => e.CreatedAt)
        .ThenBy(e => e.Id)
        .Skip((parameters.Page - 1) * parameters.PageSize)
        .Take(parameters.PageSize)
        .Select(e => new EmployeeResponse
        {
            Id = e.Id,
            EmployeeCode = e.EmployeeCode,
            FullName = e.FullName,
            Email = e.Email,
            Role = e.Role,
            IsActive = e.IsActive
        })
        .ToListAsync(cancellationToken);

    return new PagedResponse<EmployeeResponse>
    {
        Items = employees,
        Page = parameters.Page,
        PageSize = parameters.PageSize,
        TotalCount = totalCount
    };
}
public async Task<EmployeeResponse?> GetByIdAsync(
    Guid employeeId,
    CancellationToken cancellationToken = default)
{
    return await _context.Employees
        .AsNoTracking()
        .Where(e => e.Id == employeeId)
        .Select(e => new EmployeeResponse
        {
            Id = e.Id,
            EmployeeCode = e.EmployeeCode,
            FullName = e.FullName,
            Email = e.Email,
            Role = e.Role,
            IsActive = e.IsActive
        })
        .FirstOrDefaultAsync(cancellationToken);
}

public async Task<EmployeeResponse?> UpdateAsync(
    Guid employeeId,
    UpdateEmployeeRequest request,
    CancellationToken cancellationToken = default)
{
    var employee = await _context.Employees
        .FirstOrDefaultAsync(
            e => e.Id == employeeId,
            cancellationToken);

    if (employee is null)
    {
        return null;
    }

    var email = request.Email
        .Trim()
        .ToLowerInvariant();

    var employeeCode = request.EmployeeCode
        .Trim()
        .ToUpperInvariant();

    // Check duplicate email
    var emailExists = await _context.Employees
        .AnyAsync(
            e => e.Email == email &&
                 e.Id != employeeId,
            cancellationToken);

    if (emailExists)
    {
        throw new ConflictException(
            "An employee with this email already exists.");
    }

    // Check duplicate employee code
    var codeExists = await _context.Employees
        .AnyAsync(
            e => e.EmployeeCode == employeeCode &&
                 e.Id != employeeId,
            cancellationToken);

    if (codeExists)
    {
        throw new ConflictException(
            "An employee with this code already exists.");
    }

    employee.FullName = request.FullName.Trim();
    employee.Email = email;
    employee.EmployeeCode = employeeCode;
    employee.UpdatedAt = DateTime.UtcNow;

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
}