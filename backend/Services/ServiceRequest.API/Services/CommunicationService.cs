using Microsoft.EntityFrameworkCore;
using ServiceRequest.API.Data;
using ServiceRequest.API.DTOs;
using ServiceRequest.API.Interfaces;
using ServiceRequest.API.Models;

namespace ServiceRequest.API.Services;

public class CommunicationService : ICommunicationService
{
    private readonly ServiceRequestDbContext _context;

    public CommunicationService(ServiceRequestDbContext context)
    {
        _context = context;
    }

    public async Task<(bool Success, string? Error, Communication? Communication)> CreateAsync(CreateCommunicationDto dto, Guid actorId)
    {
        var serviceRequest = await _context.ServiceRequests
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == dto.ServiceRequestId);
        if (serviceRequest is null) return (false, "Service request not found.", null);
        if (serviceRequest.CustomerId != dto.CustomerId)
            return (false, "The communication customer does not match the service request customer.", null);

        var comm = new Communication
        {
            ServiceRequestId = dto.ServiceRequestId,
            CustomerId = dto.CustomerId,
            Channel = dto.Channel,
            Subject = dto.Subject,
            Message = dto.Message,
            CommunicatedBy = actorId
        };

        _context.Communications.Add(comm);
        await _context.SaveChangesAsync();
        return (true, null, comm);
    }

    public async Task<Communication?> GetByIdAsync(Guid id)
    {
        return await _context.Communications.FindAsync(id);
    }

    public async Task<List<Communication>> GetByRequestAsync(Guid requestId)
    {
        return await _context.Communications
            .Where(x => x.ServiceRequestId == requestId)
            .OrderByDescending(x => x.CommunicationDate)
            .ToListAsync();
    }

    public async Task<List<Communication>> GetByCustomerAsync(Guid customerId)
    {
        return await _context.Communications
            .Where(x => x.CustomerId == customerId)
            .OrderByDescending(x => x.CommunicationDate)
            .ToListAsync();
    }
}