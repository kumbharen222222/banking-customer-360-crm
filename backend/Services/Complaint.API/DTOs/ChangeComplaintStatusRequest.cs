using System.ComponentModel.DataAnnotations;
using Complaint.API.Models;

namespace Complaint.API.DTOs;

/// <summary>Payload for advancing a complaint through its allowed workflow.</summary>
public sealed record ChangeComplaintStatusRequest
{
    [EnumDataType(typeof(ComplaintStatus))]
    public required ComplaintStatus Status { get; init; }

    [StringLength(1000)]
    public string? Comment { get; init; }
}
