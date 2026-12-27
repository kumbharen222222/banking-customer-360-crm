using Customer.API.DTOs.Relationships;

namespace Customer.API.Interfaces;

public sealed record RelationshipAssignmentResult(
    CustomerRelationshipResponse Relationship,
    bool Created);

public interface ICustomerRelationshipService
{
    Task<RelationshipAssignmentResult> AssignAsync(
        Guid customerId,
        Guid relationshipManagerId,
        Guid assignedByEmployeeId,
        string bearerToken,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<CustomerRelationshipResponse>?> GetHistoryAsync(
        Guid customerId,
        CancellationToken cancellationToken);

    Task<bool> EndCurrentAsync(Guid customerId, CancellationToken cancellationToken);
}
