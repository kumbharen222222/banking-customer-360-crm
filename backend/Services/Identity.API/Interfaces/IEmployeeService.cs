using Identity.API.DTOs.Employees;
using Identity.API.DTOs.Common;
using Identity.API.Models.Enums;

namespace Identity.API.Interfaces;

public interface IEmployeeService
{
    Task<EmployeeResponse> CreateAsync(
        CreateEmployeeRequest request,
        CancellationToken cancellationToken = default);

    Task<PagedResponse<EmployeeResponse>> GetAllAsync(
    EmployeeQueryParameters parameters,
    CancellationToken cancellationToken = default);

Task<EmployeeResponse?> GetByIdAsync(
    Guid employeeId,
    CancellationToken cancellationToken = default);

Task<EmployeeResponse?> UpdateAsync(
    Guid employeeId,
    UpdateEmployeeRequest request,
    CancellationToken cancellationToken = default);

    Task<EmployeeResponse?> UpdateRoleAsync(
        Guid employeeId,
        EmployeeRole role,
        Guid requestingEmployeeId,
        int requestingTokenVersion,
        CancellationToken cancellationToken = default);

    Task<EmployeeResponse?> UpdateStatusAsync(
        Guid employeeId,
        bool isActive,
        Guid requestingEmployeeId,
        int requestingTokenVersion,
        CancellationToken cancellationToken = default);
}