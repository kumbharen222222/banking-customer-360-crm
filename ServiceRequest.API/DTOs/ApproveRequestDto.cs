namespace ServiceRequest.API.DTOs;

public class ApproveRequestDto
{
    public Guid ApproverId { get; set; }
    public string? Remarks { get; set; }
}