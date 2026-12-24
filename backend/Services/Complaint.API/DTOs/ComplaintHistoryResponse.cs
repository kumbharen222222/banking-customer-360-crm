using Complaint.API.Models;

namespace Complaint.API.DTOs;

/// <summary>Auditable event recorded for a complaint.</summary>
public sealed record ComplaintHistoryResponse(
    Guid HistoryId,
    ComplaintEventType EventType,
    string? OldValue,
    string? NewValue,
    string? Comment,
    string ChangedBy,
    DateTimeOffset ChangedAtUtc);
