namespace Complaint.API.DTOs;

/// <summary>Complaint totals grouped by workflow and SLA state.</summary>
public sealed record ComplaintDashboardResponse(
    int Total,
    int Open,
    int Assigned,
    int InProgress,
    int Resolved,
    int Closed,
    int Overdue,
    int DueSoon);
