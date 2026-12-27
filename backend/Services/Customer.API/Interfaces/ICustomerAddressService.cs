using Customer.API.DTOs.Addresses;

namespace Customer.API.Interfaces;

public interface ICustomerAddressService
{
    Task<IReadOnlyList<CustomerAddressResponse>?> GetAllAsync(
        Guid customerId,
        CancellationToken cancellationToken);

    Task<CustomerAddressResponse?> GetByIdAsync(
        Guid customerId,
        Guid addressId,
        CancellationToken cancellationToken);

    Task<CustomerAddressResponse> CreateAsync(
        Guid customerId,
        CreateCustomerAddressRequest request,
        CancellationToken cancellationToken);

    Task<CustomerAddressResponse?> UpdateAsync(
        Guid customerId,
        Guid addressId,
        UpdateCustomerAddressRequest request,
        CancellationToken cancellationToken);

    Task<bool> DeleteAsync(Guid customerId, Guid addressId, CancellationToken cancellationToken);

    Task<CustomerAddressResponse?> SetPrimaryAsync(
        Guid customerId,
        Guid addressId,
        CancellationToken cancellationToken);
}
