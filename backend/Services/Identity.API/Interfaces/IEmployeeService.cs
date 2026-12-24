using Identity.API.DTOs.Employees;

namespace Identity.API.Interfaces;

public interface IEmployeeService
{
    Task<EmployeeResponse> CreateAsync(
        CreateEmployeeRequest request,
        CancellationToken cancellationToken = default);
}