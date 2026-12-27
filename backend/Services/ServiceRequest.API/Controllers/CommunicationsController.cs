using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ServiceRequest.API.Configuration;
using ServiceRequest.API.DTOs;
using ServiceRequest.API.Interfaces;

namespace ServiceRequest.API.Controllers;

[ApiController]
[Route("api/communications")]
[Authorize(Policy = ServiceRequestRoles.AllEmployeesPolicy)]
public class CommunicationsController : ControllerBase
{
    private readonly ICommunicationService _service;

    public CommunicationsController(ICommunicationService service)
    {
        _service = service;
    }

    [HttpPost]
    public async Task<IActionResult> Create(CreateCommunicationDto dto)
    {
        var actorId = GetEmployeeId();
        if (actorId is null) return Unauthorized();

        var (success, error, comm) = await _service.CreateAsync(dto, actorId.Value);
        if (!success)
        {
            return error?.Contains("mismatch", StringComparison.OrdinalIgnoreCase) == true
                ? BadRequest(error)
                : NotFound(error);
        }
        return CreatedAtAction(nameof(GetById), new { id = comm!.Id }, comm);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var comm = await _service.GetByIdAsync(id);
        return comm == null ? NotFound() : Ok(comm);
    }

    [HttpGet("request/{requestId:guid}")]
    public async Task<IActionResult> GetByRequest(Guid requestId)
        => Ok(await _service.GetByRequestAsync(requestId));

    [HttpGet("customer/{customerId:guid}")]
    public async Task<IActionResult> GetByCustomer(Guid customerId)
        => Ok(await _service.GetByCustomerAsync(customerId));

    private Guid? GetEmployeeId()
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Guid.TryParse(value, out var id) && id != Guid.Empty ? id : null;
    }
}