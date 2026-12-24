using Customer.API.DTOs.Common;
using Customer.API.DTOs.Customers;
using Customer.API.Models.Enums;

namespace Customer.API.Interfaces;

public interface ICustomerService
{
    Task<CustomerResponse> CreateAsync(
        CreateCustomerRequest request,
        Guid actingEmployeeId,
        CancellationToken cancellationToken);

    Task<PagedResponse<CustomerListItemResponse>> SearchAsync(
        CustomerQueryParameters parameters,
        CancellationToken cancellationToken);

    Task<CustomerResponse?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<CustomerResponse?> UpdateAsync(
        Guid id,
        UpdateCustomerRequest request,
        Guid actingEmployeeId,
        CancellationToken cancellationToken);

    Task<CustomerResponse?> UpdateStatusAsync(
        Guid id,
        CustomerStatus status,
        Guid actingEmployeeId,
        CancellationToken cancellationToken);

    Task<CustomerDashboardResponse?> GetDashboardAsync(Guid id, CancellationToken cancellationToken);

    Task<CustomerDashboardSummaryResponse> GetDashboardSummaryAsync(CancellationToken cancellationToken);
}
