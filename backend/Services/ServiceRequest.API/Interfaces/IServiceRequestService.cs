using ServiceRequest.API.DTOs;
using ServiceRequest.API.Enums;

namespace ServiceRequest.API.Interfaces;

public interface IServiceRequestService
{
    Task<Models.ServiceRequest> CreateAsync(CreateServiceRequestDto dto, Guid actorId, string authorizationHeader, CancellationToken cancellationToken);
    Task<List<Models.ServiceRequest>> GetAllAsync();
    Task<Models.ServiceRequest?> GetByIdAsync(Guid id);
    Task<List<Models.ServiceRequest>> GetByCustomerAsync(Guid customerId);
    Task<List<Models.ServiceRequest>> GetByStatusAsync(RequestStatus status);
    Task<Models.ServiceRequest?> UpdateAsync(Guid id, UpdateServiceRequestDto dto);
    Task<Models.ServiceRequest?> AssignAsync(Guid id, Guid assigneeEmployeeId, Guid actorId);
    Task<(bool Success, string? Error, Models.ServiceRequest? Request)> CancelAsync(Guid id, Guid actorId);
}