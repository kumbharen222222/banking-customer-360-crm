using Complaint.API.Models;

namespace Complaint.API.DTOs;

/// <summary>Filters and pagination options for complaint list endpoints.</summary>
public sealed record ComplaintListQuery(
    int Page,
    int PageSize,
    string? Search,
    Guid? CustomerId,
    ComplaintStatus? Status,
    ComplaintPriority? Priority,
    string? Category,
    string? AssignedTo,
    DateTimeOffset? CreatedFromUtc,
    DateTimeOffset? CreatedToUtc,
    bool? Overdue);
