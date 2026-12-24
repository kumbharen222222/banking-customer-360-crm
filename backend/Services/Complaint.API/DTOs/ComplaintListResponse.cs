namespace Complaint.API.DTOs;

/// <summary>A page of complaint summaries and pagination metadata.</summary>
public sealed record ComplaintListResponse(
    IReadOnlyList<ComplaintSummaryResponse> Items,
    int Page,
    int PageSize,
    int TotalCount,
    int TotalPages);
