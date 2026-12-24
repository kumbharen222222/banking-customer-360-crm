using ServiceRequest.API.Enums;

namespace ServiceRequest.API.Models;

public class Communication
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ServiceRequestId { get; set; }
    public Guid CustomerId { get; set; }
    public CommunicationChannel Channel { get; set; }
    public string Subject { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public Guid CommunicatedBy { get; set; }
    public DateTime CommunicationDate { get; set; } = DateTime.UtcNow;

    public ServiceRequest? ServiceRequest { get; set; }
}