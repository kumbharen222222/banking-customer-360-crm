namespace Complaint.API.Models;

public sealed class ComplaintHistory
{
    public Guid HistoryId { get; set; }

    public Guid ComplaintId { get; set; }

    public Complaint Complaint { get; set; } = null!;

    public ComplaintEventType EventType { get; set; }

    public string? OldValue { get; set; }

    public string? NewValue { get; set; }

    public string? Comment { get; set; }

    public string ChangedBy { get; set; } = string.Empty;

    public DateTimeOffset ChangedAtUtc { get; set; }
}
