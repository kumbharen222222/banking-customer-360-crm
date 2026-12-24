namespace Complaint.API.Models;

public sealed class Complaint
{
    public Guid ComplaintId { get; set; }

    public Guid CustomerId { get; set; }

    public string? CustomerDisplayName { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public Guid CategoryId { get; set; }

    public ComplaintCategory Category { get; set; } = null!;

    public ComplaintPriority Priority { get; set; }

    public ComplaintStatus Status { get; set; }

    public string? AssignedTo { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; }

    public DateTimeOffset UpdatedAtUtc { get; set; }

    public DateTimeOffset SlaDueAtUtc { get; set; }

    public DateTimeOffset? ResolvedAtUtc { get; set; }

    public DateTimeOffset? ClosedAtUtc { get; set; }

    public string? ResolutionDetails { get; set; }

    public ICollection<ComplaintHistory> History { get; set; } = new List<ComplaintHistory>();
}
