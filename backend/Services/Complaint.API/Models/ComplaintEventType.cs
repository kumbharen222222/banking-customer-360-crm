namespace Complaint.API.Models;

public enum ComplaintEventType
{
    Created,
    Assigned,
    PriorityChanged,
    StatusChanged,
    NoteAdded,
    Resolved,
    Closed
}
