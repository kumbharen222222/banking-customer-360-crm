using Customer.API.DTOs.Addresses;
using Customer.API.Models.Enums;

namespace Customer.API.DTOs.Customers;

/// <summary>Customer-owned data for a single-customer dashboard.</summary>
public sealed record CustomerDashboardResponse(
    Guid CustomerId,
    string CustomerNumber,
    string FirstName,
    string LastName,
    string Email,
    string PhoneNumber,
    CustomerStatus Status,
    CustomerAddressResponse? PrimaryAddress,
    Guid? CurrentRelationshipManagerId,
    int RelationshipAssignmentCount,
    DateTimeOffset? CurrentRelationshipAssignedAt,
    DateTimeOffset RegisteredAt,
    DateTimeOffset? LastUpdatedAt);
