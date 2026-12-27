using System.ComponentModel.DataAnnotations;

namespace Complaint.API.DTOs;

/// <summary>Payload for recording a complaint resolution.</summary>
public sealed record ResolveComplaintRequest
{
    [Required, StringLength(4000)]
    public required string ResolutionDetails { get; init; }
}
