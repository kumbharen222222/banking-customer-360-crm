using Complaint.API.DTOs;

namespace Complaint.API.Interfaces;

public interface IComplaintService
{
    Task<ComplaintListResponse> GetAllAsync(
        ComplaintListQuery query,
        string? assignedToUserId,
        CancellationToken cancellationToken);

    Task<ComplaintListResponse> GetForCustomerAsync(
        Guid customerId,
        ComplaintListQuery query,
        string? assignedToUserId,
        string authorizationHeader,
        CancellationToken cancellationToken);

    Task<ComplaintDetailResponse?> GetByIdAsync(
        Guid complaintId,
        string? assignedToUserId,
        CancellationToken cancellationToken);

    Task<ComplaintDetailResponse> CreateAsync(
        CreateComplaintRequest request,
        string actorId,
        string authorizationHeader,
        CancellationToken cancellationToken);

    Task<ComplaintDetailResponse?> AssignAsync(
        Guid complaintId,
        AssignComplaintRequest request,
        string actorId,
        CancellationToken cancellationToken);

    Task<ComplaintDetailResponse?> ChangePriorityAsync(
        Guid complaintId,
        ChangeComplaintPriorityRequest request,
        string actorId,
        CancellationToken cancellationToken);

    Task<ComplaintDetailResponse?> ChangeStatusAsync(
        Guid complaintId,
        ChangeComplaintStatusRequest request,
        string actorId,
        bool canClose,
        CancellationToken cancellationToken);

    Task<ComplaintDetailResponse?> AddNoteAsync(
        Guid complaintId,
        AddComplaintNoteRequest request,
        string actorId,
        bool canManageAll,
        CancellationToken cancellationToken);

    Task<ComplaintDetailResponse?> ResolveAsync(
        Guid complaintId,
        ResolveComplaintRequest request,
        string actorId,
        bool canManageAll,
        CancellationToken cancellationToken);

    Task<ComplaintDashboardResponse> GetDashboardAsync(
        string? assignedToUserId,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<ComplaintCategoryResponse>> GetCategoriesAsync(
        CancellationToken cancellationToken);
}
