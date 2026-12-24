namespace ServiceRequest.API.DTOs;

public class UpdateServiceRequestDto
{
    public string Description { get; set; } = string.Empty;
    public string Priority { get; set; } = "Normal";
}