using Customer.API.Models.Enums;

namespace Customer.API.DTOs.Customers;

/// <summary>Customer summary returned in search results.</summary>
public sealed record CustomerListItemResponse(
    Guid Id,
    string CustomerNumber,
    string FirstName,
    string LastName,
    string Email,
    string PhoneNumber,
    CustomerStatus Status,
    DateTimeOffset CreatedAt,
    Guid? CurrentRelationshipManagerId);
