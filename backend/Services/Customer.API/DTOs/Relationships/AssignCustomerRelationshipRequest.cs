using System.ComponentModel.DataAnnotations;

namespace Customer.API.DTOs.Relationships;

/// <summary>Relationship manager identifier to assign to a customer.</summary>
public sealed record AssignCustomerRelationshipRequest
{
    /// <summary>Identity.API employee identifier for an active RelationshipManager.</summary>
    [Required]
    public Guid RelationshipManagerId { get; init; }
}
