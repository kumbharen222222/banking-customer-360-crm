using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ServiceRequest.API.Configuration;
using ServiceRequest.API.DTOs;
using ServiceRequest.API.Enums;
using ServiceRequest.API.Interfaces;

namespace ServiceRequest.API.Controllers;

[ApiController]
[Route("api/service-requests")]
[Authorize(Policy = ServiceRequestRoles.AllEmployeesPolicy)]
public class ServiceRequestsController : ControllerBase
{
    private readonly IServiceRequestService _service;

    public ServiceRequestsController(IServiceRequestService service)
    {
        _service = service;
    }

    [HttpPost]
    public async Task<IActionResult> Create(CreateServiceRequestDto dto, CancellationToken cancellationToken)
    {
        var actorId = GetEmployeeId();
        if (actorId is null) return Unauthorized();

        if (dto.CustomerId == Guid.Empty || string.IsNullOrWhiteSpace(dto.Description))
            return BadRequest("CustomerId and Description are required.");

        var request = await _service.CreateAsync(
            dto,
            actorId.Value,
            Request.Headers.Authorization.ToString(),
            cancellationToken);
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
    [Authorize(Policy = ServiceRequestRoles.OperationsOrAdminPolicy)]
    public async Task<IActionResult> Assign(Guid id, [FromBody] Guid employeeId)
    {
        var actorId = GetEmployeeId();
        if (actorId is null) return Unauthorized();

        if (employeeId == Guid.Empty)
            return BadRequest("A valid assignee employeeId is required.");

        var updated = await _service.AssignAsync(id, employeeId, actorId.Value);
        return updated == null ? NotFound() : Ok(updated);
    }

    [HttpPatch("{id:guid}/cancel")]
    [Authorize(Policy = ServiceRequestRoles.OperationsOrAdminPolicy)]
    public async Task<IActionResult> Cancel(Guid id)
    {
        var actorId = GetEmployeeId();
        if (actorId is null) return Unauthorized();

        var (success, error, request) = await _service.CancelAsync(id, actorId.Value);
        if (!success) return error == "Not found" ? NotFound() : BadRequest(error);
        return Ok(request);
    }

    private Guid? GetEmployeeId()
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Guid.TryParse(value, out var id) && id != Guid.Empty ? id : null;
    }
}