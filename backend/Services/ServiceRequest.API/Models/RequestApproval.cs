namespace ServiceRequest.API.Models;

public class RequestApproval
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ServiceRequestId { get; set; }
    public Guid ApproverId { get; set; }
    public string Decision { get; set; } = string.Empty;
    public string? Remarks { get; set; }
    public DateTime DecisionDate { get; set; } = DateTime.UtcNow;

    public ServiceRequest? ServiceRequest { get; set; }
}