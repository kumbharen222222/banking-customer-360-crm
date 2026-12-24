namespace ServiceRequest.API.DTOs;

public class RejectRequestDto
{
    public Guid ApproverId { get; set; }
    public string Remarks { get; set; } = string.Empty;
}