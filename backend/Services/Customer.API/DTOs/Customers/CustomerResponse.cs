using Customer.API.DTOs.Addresses;
using Customer.API.Models.Enums;

namespace Customer.API.DTOs.Customers;

/// <summary>Customer profile returned by Customer.API.</summary>
public sealed record CustomerResponse(
    Guid Id,
    string CustomerNumber,
    string FirstName,
    string LastName,
    string Email,
    string PhoneNumber,
    DateOnly DateOfBirth,
    CustomerStatus Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt,
    Guid? CurrentRelationshipManagerId,
    IReadOnlyList<CustomerAddressResponse> Addresses);
