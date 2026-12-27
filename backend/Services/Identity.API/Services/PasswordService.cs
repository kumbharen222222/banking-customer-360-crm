using Identity.API.Interfaces;
using Identity.API.Models;
using Microsoft.AspNetCore.Identity;

namespace Identity.API.Services;

public class PasswordService : IPasswordService
{
    private readonly PasswordHasher<Employee> _passwordHasher = new();

    public string HashPassword(Employee employee, string password)
    {
        return _passwordHasher.HashPassword(employee, password);
    }

    public bool VerifyPassword(Employee employee, string password)
    {
        var result = _passwordHasher.VerifyHashedPassword(
            employee,
            employee.PasswordHash,
            password
        );

        return result == PasswordVerificationResult.Success ||
               result == PasswordVerificationResult.SuccessRehashNeeded;
    }
}