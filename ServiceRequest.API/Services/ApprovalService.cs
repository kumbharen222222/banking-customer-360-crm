using Microsoft.EntityFrameworkCore;
using ServiceRequest.API.Data;
using ServiceRequest.API.DTOs;
using ServiceRequest.API.Enums;
using ServiceRequest.API.Interfaces;
using ServiceRequest.API.Models;

namespace ServiceRequest.API.Services;

public class ApprovalService : IApprovalService
{
    private readonly ServiceRequestDbContext _context;

    public ApprovalService(ServiceRequestDbContext context)
    {
        _context = context;
    }

    public async Task<List<Models.ServiceRequest>> GetPendingAsync()
    {
        return await _context.ServiceRequests
            .Where(x => x.Status == RequestStatus.Pending || x.Status == RequestStatus.UnderReview)
            .OrderBy(x => x.CreatedAt)
            .ToListAsync();
    }

    public async Task<(bool Success, string? Error, Models.ServiceRequest? Request)> ApproveAsync(Guid requestId, ApproveRequestDto dto)
    {
        var request = await _context.ServiceRequests.FindAsync(requestId);
        if (request == null) return (false, "Not found", null);

        if (request.Status != RequestStatus.Pending && request.Status != RequestStatus.UnderReview)
            return (false, $"Cannot approve a request with status {request.Status}.", null);

        var oldStatus = request.Status;
        request.Status = RequestStatus.Approved;
        request.UpdatedAt = DateTime.UtcNow;

        _context.RequestApprovals.Add(new RequestApproval
        {
            ServiceRequestId = requestId,
            ApproverId = dto.ApproverId,
            Decision = "Approved",
            Remarks = dto.Remarks
        });

        _context.RequestStatusHistory.Add(new RequestStatusHistory
        {
            ServiceRequestId = requestId,
            OldStatus = oldStatus,
            NewStatus = RequestStatus.Approved,
            ChangedBy = dto.ApproverId,
            Remarks = dto.Remarks ?? "Request approved"
        });

        await _context.SaveChangesAsync();
        return (true, null, request);
    }

    public async Task<(bool Success, string? Error, Models.ServiceRequest? Request)> RejectAsync(Guid requestId, RejectRequestDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Remarks))
            return (false, "Remarks/reason are required when rejecting a request.", null);

        var request = await _context.ServiceRequests.FindAsync(requestId);
        if (request == null) return (false, "Not found", null);

        if (request.Status != RequestStatus.Pending && request.Status != RequestStatus.UnderReview)
            return (false, $"Cannot reject a request with status {request.Status}.", null);

        var oldStatus = request.Status;
        request.Status = RequestStatus.Rejected;
        request.UpdatedAt = DateTime.UtcNow;

        _context.RequestApprovals.Add(new RequestApproval
        {
            ServiceRequestId = requestId,
            ApproverId = dto.ApproverId,
            Decision = "Rejected",
            Remarks = dto.Remarks
        });

        _context.RequestStatusHistory.Add(new RequestStatusHistory
        {
            ServiceRequestId = requestId,
            OldStatus = oldStatus,
            NewStatus = RequestStatus.Rejected,
            ChangedBy = dto.ApproverId,
            Remarks = dto.Remarks
        });

        await _context.SaveChangesAsync();
        return (true, null, request);
    }

    public async Task<List<RequestApproval>> GetHistoryAsync(Guid requestId)
    {
        return await _context.RequestApprovals
            .Where(x => x.ServiceRequestId == requestId)
            .OrderByDescending(x => x.DecisionDate)
            .ToListAsync();
    }
}