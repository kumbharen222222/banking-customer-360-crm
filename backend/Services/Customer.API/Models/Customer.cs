using Customer.API.Models.Enums;

namespace Customer.API.Models;

public sealed class Customer
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string CustomerNumber { get; set; } = string.Empty;

    public string FirstName { get; set; } = string.Empty;

    public string LastName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string PhoneNumber { get; set; } = string.Empty;

    public DateOnly DateOfBirth { get; set; }

    public CustomerStatus Status { get; set; } = CustomerStatus.Active;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAt { get; set; }

    public Guid CreatedByEmployeeId { get; set; }

    public Guid? UpdatedByEmployeeId { get; set; }

    public ICollection<CustomerAddress> Addresses { get; set; } = new List<CustomerAddress>();

    public ICollection<CustomerRelationship> Relationships { get; set; } = new List<CustomerRelationship>();
}
