using Complaint.API.Models;

namespace Complaint.API.DTOs;

/// <summary>Compact complaint representation for lists and Customer 360 views.</summary>
public sealed record ComplaintSummaryResponse(
    Guid ComplaintId,
    Guid CustomerId,
    string Title,
    string Category,
    ComplaintPriority Priority,
    ComplaintStatus Status,
    string? AssignedTo,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset SlaDueAtUtc,
    DateTimeOffset? ResolvedAtUtc,
    bool IsOverdue,
    bool IsDueSoon);
