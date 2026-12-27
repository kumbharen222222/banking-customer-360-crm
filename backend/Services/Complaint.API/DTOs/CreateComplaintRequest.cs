using System.ComponentModel.DataAnnotations;
using Complaint.API.Models;

namespace Complaint.API.DTOs;

/// <summary>Payload for registering a complaint.</summary>
public sealed record CreateComplaintRequest
{
    [Required]
    public required Guid CustomerId { get; init; }

    [Required, StringLength(200)]
    public required string Title { get; init; }

    [Required, StringLength(4000)]
    public required string Description { get; init; }

    [Required, StringLength(100)]
    public required string Category { get; init; }

    [EnumDataType(typeof(ComplaintPriority))]
    public required ComplaintPriority Priority { get; init; }
}
