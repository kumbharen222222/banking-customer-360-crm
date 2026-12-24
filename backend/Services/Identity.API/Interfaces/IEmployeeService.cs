using Identity.API.DTOs.Employees;
using Identity.API.DTOs.Common;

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
}