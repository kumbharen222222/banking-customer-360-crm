using Microsoft.EntityFrameworkCore;
using ServiceRequest.API.Data;
using ServiceRequest.API.DTOs;
using ServiceRequest.API.Enums;
using ServiceRequest.API.Interfaces;
using ServiceRequest.API.Models;

namespace ServiceRequest.API.Services;

public class ServiceRequestService : IServiceRequestService
{
    private readonly ServiceRequestDbContext _context;
    private readonly ICustomerApiClient _customerApiClient;

    public ServiceRequestService(ServiceRequestDbContext context, ICustomerApiClient customerApiClient)
    {
        _context = context;
        _customerApiClient = customerApiClient;
    }

    public async Task<Models.ServiceRequest> CreateAsync(
        CreateServiceRequestDto dto,
        Guid actorId,
        string authorizationHeader,
        CancellationToken cancellationToken)
    {
        await _customerApiClient.VerifyActiveCustomerAsync(dto.CustomerId, authorizationHeader, cancellationToken);
        var request = new Models.ServiceRequest
        {
            RequestNumber = $"SR-{Guid.NewGuid():N}"[..10].ToUpper(),
            CustomerId = dto.CustomerId,
            RequestType = dto.RequestType,
            Description = dto.Description,
            Priority = dto.Priority,
            Status = RequestStatus.Pending
        };

        _context.ServiceRequests.Add(request);
        _context.RequestStatusHistory.Add(new RequestStatusHistory
        {
            ServiceRequestId = request.Id,
            OldStatus = RequestStatus.Pending,
            NewStatus = RequestStatus.Pending,
            ChangedBy = actorId,
            Remarks = "Request created"
        });

        await _context.SaveChangesAsync();
        return request;
    }

    public async Task<List<Models.ServiceRequest>> GetAllAsync()
    {
        return await _context.ServiceRequests
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync();
    }

    public async Task<Models.ServiceRequest?> GetByIdAsync(Guid id)
    {
        return await _context.ServiceRequests
            .Include(x => x.Approvals)
            .Include(x => x.StatusHistory)
            .Include(x => x.Communications)
            .FirstOrDefaultAsync(x => x.Id == id);
    }

    public async Task<List<Models.ServiceRequest>> GetByCustomerAsync(Guid customerId)
    {
        return await _context.ServiceRequests
            .Where(x => x.CustomerId == customerId)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync();
    }

    public async Task<List<Models.ServiceRequest>> GetByStatusAsync(RequestStatus status)
    {
        return await _context.ServiceRequests
            .Where(x => x.Status == status)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync();
    }

    public async Task<Models.ServiceRequest?> UpdateAsync(Guid id, UpdateServiceRequestDto dto)
    {
        var request = await _context.ServiceRequests.FindAsync(id);
        if (request == null) return null;

        request.Description = dto.Description;
        request.Priority = dto.Priority;
        request.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        return request;
    }

    public async Task<Models.ServiceRequest?> AssignAsync(Guid id, Guid assigneeEmployeeId, Guid actorId)
    {
        var request = await _context.ServiceRequests.FindAsync(id);
        if (request == null) return null;

        var oldStatus = request.Status;
        request.AssignedTo = assigneeEmployeeId;
        if (request.Status == RequestStatus.Pending)
            request.Status = RequestStatus.UnderReview;
        request.UpdatedAt = DateTime.UtcNow;

        _context.RequestStatusHistory.Add(new RequestStatusHistory
        {
            ServiceRequestId = request.Id,
            OldStatus = oldStatus,
            NewStatus = request.Status,
            ChangedBy = actorId,
            Remarks = "Assigned to employee"
        });

        await _context.SaveChangesAsync();
        return request;
    }

    public async Task<(bool Success, string? Error, Models.ServiceRequest? Request)> CancelAsync(Guid id, Guid actorId)
    {
        var request = await _context.ServiceRequests.FindAsync(id);
        if (request == null) return (false, "Not found", null);

        if (request.Status == RequestStatus.Completed || request.Status == RequestStatus.Rejected)
            return (false, $"Cannot cancel a request with status {request.Status}.", null);

        var oldStatus = request.Status;
        request.Status = RequestStatus.Cancelled;
        request.UpdatedAt = DateTime.UtcNow;

        _context.RequestStatusHistory.Add(new RequestStatusHistory
        {
            ServiceRequestId = request.Id,
            OldStatus = oldStatus,
            NewStatus = RequestStatus.Cancelled,
            ChangedBy = actorId,
            Remarks = "Request cancelled"
        });

        await _context.SaveChangesAsync();
        return (true, null, request);
    }
}