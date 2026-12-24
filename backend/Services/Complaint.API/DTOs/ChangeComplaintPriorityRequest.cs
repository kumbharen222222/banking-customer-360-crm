using System.ComponentModel.DataAnnotations;
using Complaint.API.Models;

namespace Complaint.API.DTOs;

/// <summary>Payload for changing a complaint's priority.</summary>
public sealed record ChangeComplaintPriorityRequest
{
    [EnumDataType(typeof(ComplaintPriority))]
    public required ComplaintPriority Priority { get; init; }

    [StringLength(1000)]
    public string? Comment { get; init; }
}
