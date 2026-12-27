using ServiceRequest.API.Enums;

namespace ServiceRequest.API.DTOs;

public class CreateCommunicationDto
{
    public Guid ServiceRequestId { get; set; }
    public Guid CustomerId { get; set; }
    public CommunicationChannel Channel { get; set; }
    public string Subject { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    /// <summary>Ignored by the server; communicator identity is always derived from the authenticated JWT.</summary>
    public Guid? CommunicatedBy { get; set; }
}