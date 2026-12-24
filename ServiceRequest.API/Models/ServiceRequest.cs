using ServiceRequest.API.Enums;

namespace ServiceRequest.API.Models;

public class ServiceRequest
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string RequestNumber { get; set; } = string.Empty;
    public Guid CustomerId { get; set; }
    public RequestType RequestType { get; set; }
    public string Description { get; set; } = string.Empty;
    public RequestStatus Status { get; set; } = RequestStatus.Pending;
    public string Priority { get; set; } = "Normal";
    public Guid? AssignedTo { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<RequestApproval> Approvals { get; set; } = new List<RequestApproval>();
    public ICollection<RequestStatusHistory> StatusHistory { get; set; } = new List<RequestStatusHistory>();
    public ICollection<Communication> Communications { get; set; } = new List<Communication>();
}