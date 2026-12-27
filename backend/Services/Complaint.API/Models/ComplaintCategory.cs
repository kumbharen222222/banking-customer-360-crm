namespace Complaint.API.Models;

public sealed class ComplaintCategory
{
    public Guid CategoryId { get; set; }

    public string CategoryName { get; set; } = string.Empty;

    public bool IsActive { get; set; }
}
