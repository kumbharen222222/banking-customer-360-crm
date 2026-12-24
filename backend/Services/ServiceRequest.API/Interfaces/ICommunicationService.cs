using ServiceRequest.API.DTOs;
using ServiceRequest.API.Models;

namespace ServiceRequest.API.Interfaces;

public interface ICommunicationService
{
    Task<(bool Success, string? Error, Communication? Communication)> CreateAsync(CreateCommunicationDto dto, Guid actorId);
    Task<Communication?> GetByIdAsync(Guid id);
    Task<List<Communication>> GetByRequestAsync(Guid requestId);
    Task<List<Communication>> GetByCustomerAsync(Guid customerId);
}