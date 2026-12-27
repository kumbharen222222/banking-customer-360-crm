using ServiceRequest.API.Enums;

namespace ServiceRequest.API.Models;

public class RequestStatusHistory
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ServiceRequestId { get; set; }
    public RequestStatus OldStatus { get; set; }
    public RequestStatus NewStatus { get; set; }
    public Guid ChangedBy { get; set; }
    public string? Remarks { get; set; }
    public DateTime ChangedAt { get; set; } = DateTime.UtcNow;

    public ServiceRequest? ServiceRequest { get; set; }
}