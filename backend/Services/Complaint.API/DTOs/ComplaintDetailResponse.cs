using Complaint.API.Models;

namespace Complaint.API.DTOs;

/// <summary>Complete complaint details with its history and customer display projection.</summary>
public sealed record ComplaintDetailResponse(
    Guid ComplaintId,
    Guid CustomerId,
    string? CustomerDisplayName,
    string Title,
    string Description,
    Guid CategoryId,
    string Category,
    ComplaintPriority Priority,
    ComplaintStatus Status,
    string? AssignedTo,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset UpdatedAtUtc,
    DateTimeOffset SlaDueAtUtc,
    DateTimeOffset? ResolvedAtUtc,
    DateTimeOffset? ClosedAtUtc,
    string? ResolutionDetails,
    bool IsOverdue,
    IReadOnlyList<ComplaintHistoryResponse> History);
