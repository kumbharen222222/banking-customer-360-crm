namespace Customer.API.Models;

public sealed class CustomerRelationship
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid CustomerId { get; set; }

    public Guid RelationshipManagerId { get; set; }

    public Guid AssignedByEmployeeId { get; set; }

    public DateTime AssignedAt { get; set; } = DateTime.UtcNow;

    public DateTime? EndedAt { get; set; }

    public bool IsActive { get; set; } = true;

    public Customer Customer { get; set; } = null!;
}
