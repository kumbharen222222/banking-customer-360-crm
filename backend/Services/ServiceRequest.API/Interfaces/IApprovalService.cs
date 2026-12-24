using ServiceRequest.API.DTOs;
using ServiceRequest.API.Models;

namespace ServiceRequest.API.Interfaces;

public interface IApprovalService
{
    Task<List<Models.ServiceRequest>> GetPendingAsync();
    Task<(bool Success, string? Error, Models.ServiceRequest? Request)> ApproveAsync(Guid requestId, ApproveRequestDto dto);
    Task<(bool Success, string? Error, Models.ServiceRequest? Request)> RejectAsync(Guid requestId, RejectRequestDto dto);
    Task<List<RequestApproval>> GetHistoryAsync(Guid requestId);
}