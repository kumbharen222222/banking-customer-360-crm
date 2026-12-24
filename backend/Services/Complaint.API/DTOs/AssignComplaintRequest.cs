using System.ComponentModel.DataAnnotations;

namespace Complaint.API.DTOs;

/// <summary>Payload for assigning or reassigning a complaint.</summary>
public sealed record AssignComplaintRequest
{
    [Required, StringLength(200)]
    public required string AssignedTo { get; init; }

    [StringLength(1000)]
    public string? Comment { get; init; }
}
