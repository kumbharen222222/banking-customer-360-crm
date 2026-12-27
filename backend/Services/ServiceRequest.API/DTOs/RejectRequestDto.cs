namespace ServiceRequest.API.DTOs;

public class RejectRequestDto
{
    /// <summary>Ignored by the server; approver identity is always derived from the authenticated JWT.</summary>
    public Guid? ApproverId { get; set; }
    public string Remarks { get; set; } = string.Empty;
}