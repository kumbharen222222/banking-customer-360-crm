using ServiceRequest.API.Enums;

namespace ServiceRequest.API.DTOs;

public class CreateServiceRequestDto
{
    public Guid CustomerId { get; set; }
    public RequestType RequestType { get; set; }
    public string Description { get; set; } = string.Empty;
    public string Priority { get; set; } = "Normal";
}