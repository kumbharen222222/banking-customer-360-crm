namespace Complaint.API.Models;


public sealed class Customer
{
    public Guid CustomerId { get; set; }

    public string DisplayName { get; set; } = string.Empty;

    public bool IsActive { get; set; }

    public DateTime UpdatedAtUtc { get; set; }
}