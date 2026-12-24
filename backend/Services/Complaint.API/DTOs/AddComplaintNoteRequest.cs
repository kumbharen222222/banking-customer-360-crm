using System.ComponentModel.DataAnnotations;

namespace Complaint.API.DTOs;

/// <summary>Payload for appending an investigation note to complaint history.</summary>
public sealed record AddComplaintNoteRequest
{
    [Required, StringLength(4000)]
    public required string Comment { get; init; }
}
