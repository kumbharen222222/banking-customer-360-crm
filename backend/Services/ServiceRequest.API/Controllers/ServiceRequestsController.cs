using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ServiceRequest.API.DTOs;
using ServiceRequest.API.Enums;
using ServiceRequest.API.Interfaces;

namespace ServiceRequest.API.Controllers;

[ApiController]
[Route("api/service-requests")]
[Authorize]
public class ServiceRequestsController : ControllerBase
{
    private readonly IServiceRequestService _service;

    public ServiceRequestsController(IServiceRequestService service)
    {
        _service = service;
    }

    [HttpPost]
    public async Task<IActionResult> Create(CreateServiceRequestDto dto)
    {
        if (dto.CustomerId == Guid.Empty || string.IsNullOrWhiteSpace(dto.Description))
            return BadRequest("CustomerId and Description are required.");

        var request = await _service.CreateAsync(dto);
        return CreatedAtAction(nameof(GetById), new { id = request.Id }, request);
    }

    [HttpGet]
    public async Task<IActionResult> GetAll() => Ok(await _service.GetAllAsync());

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var request = await _service.GetByIdAsync(id);
        return request == null ? NotFound() : Ok(request);
    }

    [HttpGet("customer/{customerId:guid}")]
    public async Task<IActionResult> GetByCustomer(Guid customerId)
        => Ok(await _service.GetByCustomerAsync(customerId));

    [HttpGet("status/{status}")]
    public async Task<IActionResult> GetByStatus(RequestStatus status)
        => Ok(await _service.GetByStatusAsync(status));

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, UpdateServiceRequestDto dto)
    {
        var updated = await _service.UpdateAsync(id, dto);
        return updated == null ? NotFound() : Ok(updated);
    }

    [HttpPatch("{id:guid}/assign")]
    public async Task<IActionResult> Assign(Guid id, [FromBody] Guid employeeId)
    {
        var updated = await _service.AssignAsync(id, employeeId);
        return updated == null ? NotFound() : Ok(updated);
    }

    [HttpPatch("{id:guid}/cancel")]
    public async Task<IActionResult> Cancel(Guid id)
    {
        var (success, error, request) = await _service.CancelAsync(id);
        if (!success) return error == "Not found" ? NotFound() : BadRequest(error);
        return Ok(request);
    }
}