using Identity.API.Data;
using Identity.API.DTOs.Employees;
using Identity.API.Exceptions;
using Identity.API.Interfaces;
using Identity.API.Models;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Identity.API.DTOs.Common;
using Identity.API.Models.Enums;
using System.Data;
using System.ComponentModel.DataAnnotations;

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
            TokenVersion = 0,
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

public async Task<EmployeeResponse?> UpdateRoleAsync(
    Guid employeeId,
    EmployeeRole role,
    Guid requestingEmployeeId,
    int requestingTokenVersion,
    CancellationToken cancellationToken = default)
{
    if (!Enum.IsDefined(role))
    {
        throw new ValidationException("The requested employee role is invalid.");
    }

    return await UpdatePrivilegeStateAsync(
        employeeId,
        requestingEmployeeId,
        requestingTokenVersion,
        role,
        null,
        cancellationToken);
}

public async Task<EmployeeResponse?> UpdateStatusAsync(
    Guid employeeId,
    bool isActive,
    Guid requestingEmployeeId,
    int requestingTokenVersion,
    CancellationToken cancellationToken = default)
{
    return await UpdatePrivilegeStateAsync(
        employeeId,
        requestingEmployeeId,
        requestingTokenVersion,
        null,
        isActive,
        cancellationToken);
}

private async Task<EmployeeResponse?> UpdatePrivilegeStateAsync(
    Guid employeeId,
    Guid requestingEmployeeId,
    int requestingTokenVersion,
    EmployeeRole? requestedRole,
    bool? requestedIsActive,
    CancellationToken cancellationToken)
{
    await using var transaction = await _context.Database.BeginTransactionAsync(
        IsolationLevel.Serializable,
        cancellationToken);

    await _context.Database.ExecuteSqlRawAsync(
        """
        DECLARE @lockResult int;
        EXEC @lockResult = sys.sp_getapplock
            @Resource = 'Identity.ActiveAdminInvariant',
            @LockMode = 'Exclusive',
            @LockOwner = 'Transaction',
            @LockTimeout = 10000;
        IF @lockResult < 0
            THROW 51000, 'Could not acquire the administrator state lock.', 1;
        """,
        cancellationToken);

    var requester = await _context.Employees
        .AsNoTracking()
        .Where(e => e.Id == requestingEmployeeId)
        .Select(e => new { e.IsActive, e.Role, e.TokenVersion })
        .FirstOrDefaultAsync(cancellationToken);

    if (requester is null ||
        !requester.IsActive ||
        requester.Role != EmployeeRole.Admin ||
        requester.TokenVersion != requestingTokenVersion)
    {
        throw new UnauthorizedAccessException("Administrator authorization is no longer valid.");
    }

    var employee = await _context.Employees
        .AsNoTracking()
        .FirstOrDefaultAsync(e => e.Id == employeeId, cancellationToken);

    if (employee is null)
    {
        return null;
    }

    var resultingRole = requestedRole ?? employee.Role;
    var resultingIsActive = requestedIsActive ?? employee.IsActive;
    var roleChanged = resultingRole != employee.Role;
    var statusChanged = resultingIsActive != employee.IsActive;

    var removesActiveAdministrator =
        employee.IsActive &&
        employee.Role == EmployeeRole.Admin &&
        (resultingRole != EmployeeRole.Admin || !resultingIsActive);

    if (removesActiveAdministrator)
    {
        var activeAdministratorCount = await _context.Employees
            .CountAsync(e => e.IsActive && e.Role == EmployeeRole.Admin, cancellationToken);

        if (activeAdministratorCount <= 1)
        {
            throw new ConflictException("The last active administrator cannot be demoted or deactivated.");
        }
    }

    if (employee.Id == requestingEmployeeId &&
        employee.Role == EmployeeRole.Admin &&
        roleChanged &&
        resultingRole != EmployeeRole.Admin)
    {
        throw new ConflictException("Administrators cannot demote themselves.");
    }

    if (employee.Id == requestingEmployeeId &&
        employee.Role == EmployeeRole.Admin &&
        statusChanged &&
        !resultingIsActive)
    {
        throw new ConflictException("Administrators cannot deactivate themselves.");
    }

    if (!roleChanged && !statusChanged)
    {
        await transaction.CommitAsync(cancellationToken);
        return MapToResponse(employee);
    }

    var updatedAt = DateTime.UtcNow;
    var updated = await _context.Employees
        .Where(e => e.Id == employeeId)
        .ExecuteUpdateAsync(setters => setters
            .SetProperty(e => e.Role, resultingRole)
            .SetProperty(e => e.IsActive, resultingIsActive)
            .SetProperty(e => e.TokenVersion, e => e.TokenVersion + 1)
            .SetProperty(e => e.UpdatedAt, updatedAt), cancellationToken);

    if (updated == 0)
    {
        return null;
    }

    await transaction.CommitAsync(cancellationToken);
    var response = MapToResponse(employee);
    response.Role = resultingRole;
    response.IsActive = resultingIsActive;
    return response;
}
}