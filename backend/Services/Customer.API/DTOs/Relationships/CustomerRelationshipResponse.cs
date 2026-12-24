namespace Customer.API.DTOs.Relationships;

/// <summary>Current or historical manager assignment for a customer.</summary>
public sealed record CustomerRelationshipResponse(
    Guid Id,
    Guid CustomerId,
    Guid RelationshipManagerId,
    Guid AssignedByEmployeeId,
    DateTimeOffset AssignedAt,
    DateTimeOffset? EndedAt,
    bool IsActive);
