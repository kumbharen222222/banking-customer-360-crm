using Customer.API.Models.Enums;

namespace Customer.API.DTOs.Addresses;

/// <summary>Address information returned for a customer.</summary>
public sealed record CustomerAddressResponse(
    Guid Id,
    Guid CustomerId,
    AddressType AddressType,
    string AddressLine1,
    string? AddressLine2,
    string City,
    string State,
    string PostalCode,
    string Country,
    bool IsPrimary,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt);
