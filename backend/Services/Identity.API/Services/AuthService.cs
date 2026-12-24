using Identity.API.Data;
using Identity.API.DTOs.Auth;
using Identity.API.DTOs.Employees;
using Identity.API.Exceptions;
using Identity.API.Interfaces;
using Identity.API.Models.Settings;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using System.ComponentModel.DataAnnotations;

namespace Identity.API.Services;

public class AuthService : IAuthService
{
    private readonly IdentityDbContext _context;
    private readonly IPasswordService _passwordService;
    private readonly ITokenService _tokenService;
    private readonly JwtSettings _jwtSettings;

    public AuthService(
        IdentityDbContext context,
        IPasswordService passwordService,
        ITokenService tokenService,
        IOptions<JwtSettings> jwtSettings)
    {
        _context = context;
        _passwordService = passwordService;
        _tokenService = tokenService;
        _jwtSettings = jwtSettings.Value;
    }

    public async Task<LoginResponse?> LoginAsync(
        LoginRequest request,
        CancellationToken cancellationToken = default)
    {
        var email = request.Email.Trim().ToLowerInvariant();

        var employee = await _context.Employees
            .AsNoTracking()
            .FirstOrDefaultAsync(
                e => e.Email == email,
                cancellationToken);

        if (employee is null || !employee.IsActive)
        {
            return null;
        }

        var isPasswordValid = _passwordService.VerifyPassword(
            employee,
            request.Password);

        if (!isPasswordValid)
        {
            return null;
        }

        var token = _tokenService.GenerateToken(employee);

        return new LoginResponse
        {
            AccessToken = token,
            TokenType = "Bearer",
            ExpiresIn = _jwtSettings.ExpirationMinutes * 60,

            Employee = new EmployeeResponse
            {
                Id = employee.Id,
                EmployeeCode = employee.EmployeeCode,
                FullName = employee.FullName,
                Email = employee.Email,
                Role = employee.Role,
                IsActive = employee.IsActive
            }
        };
    }
    public async Task<EmployeeResponse?> GetCurrentEmployeeAsync(
    Guid employeeId,
    CancellationToken cancellationToken = default)
{
    return await _context.Employees
        .AsNoTracking()
        .Where(e => e.Id == employeeId && e.IsActive)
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

    public async Task ChangePasswordAsync(
        Guid employeeId,
        string currentPassword,
        string newPassword,
        CancellationToken cancellationToken = default)
    {
        if (newPassword.Length < 12)
        {
            throw new ValidationException(
                "The new password must contain at least 12 characters.");
        }

        var employee = await _context.Employees
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == employeeId && e.IsActive, cancellationToken);

        if (employee is null)
        {
            throw new UnauthorizedAccessException("Employee account is unavailable.");
        }

        if (!_passwordService.VerifyPassword(employee, currentPassword))
        {
            throw new ValidationException("The current password is incorrect.");
        }

        if (_passwordService.VerifyPassword(employee, newPassword))
        {
            throw new ValidationException("The new password must differ from the current password.");
        }

        var newPasswordHash = _passwordService.HashPassword(employee, newPassword);
        var updated = await _context.Employees
            .Where(e => e.Id == employeeId && e.IsActive && e.PasswordHash == employee.PasswordHash)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(e => e.PasswordHash, newPasswordHash)
                .SetProperty(e => e.TokenVersion, e => e.TokenVersion + 1)
                .SetProperty(e => e.UpdatedAt, DateTime.UtcNow), cancellationToken);

        if (updated == 0)
        {
            throw new ConflictException(
                "The employee account changed while the password was being updated. Retry the request.");
        }
    }
}