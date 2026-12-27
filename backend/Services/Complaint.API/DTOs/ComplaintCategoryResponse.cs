namespace Complaint.API.DTOs;

/// <summary>Category available for complaint registration.</summary>
public sealed record ComplaintCategoryResponse(Guid CategoryId, string CategoryName);
