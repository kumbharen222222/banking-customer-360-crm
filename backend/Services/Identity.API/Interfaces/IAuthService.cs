using Identity.API.DTOs.Auth;
using Identity.API.DTOs.Employees;

namespace Identity.API.Interfaces;

public interface IAuthService
{
    Task<LoginResponse?> LoginAsync(
        LoginRequest request,
        CancellationToken cancellationToken = default);

    Task<EmployeeResponse?> GetCurrentEmployeeAsync(
    Guid employeeId,
    CancellationToken cancellationToken = default);

    Task ChangePasswordAsync(
        Guid employeeId,
        string currentPassword,
        string newPassword,
        CancellationToken cancellationToken = default);
}