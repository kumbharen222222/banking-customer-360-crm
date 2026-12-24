using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ServiceRequest.API.DTOs;
using ServiceRequest.API.Interfaces;

namespace ServiceRequest.API.Controllers;

[ApiController]
[Route("api/communications")]
[Authorize]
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
        var (success, error, comm) = await _service.CreateAsync(dto);
        if (!success) return NotFound(error);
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
}