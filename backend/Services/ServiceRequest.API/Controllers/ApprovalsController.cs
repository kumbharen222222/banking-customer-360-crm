using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ServiceRequest.API.Configuration;
using ServiceRequest.API.DTOs;
using ServiceRequest.API.Interfaces;

namespace ServiceRequest.API.Controllers;

[ApiController]
[Route("api/approvals")]
[Authorize(Policy = ServiceRequestRoles.AllEmployeesPolicy)]
public class ApprovalsController : ControllerBase
{
    private readonly IApprovalService _service;

    public ApprovalsController(IApprovalService service)
    {
        _service = service;
    }

    [HttpGet("pending")]
    public async Task<IActionResult> GetPending() => Ok(await _service.GetPendingAsync());

    [HttpPost("{requestId:guid}/approve")]
    [Authorize(Policy = ServiceRequestRoles.OperationsOrAdminPolicy)]
    public async Task<IActionResult> Approve(Guid requestId, ApproveRequestDto dto)
    {
        var actorId = GetEmployeeId();
        if (actorId is null) return Unauthorized();

        var (success, error, request) = await _service.ApproveAsync(requestId, dto, actorId.Value);
        if (!success) return error == "Not found" ? NotFound() : BadRequest(error);
        return Ok(request);
    }

    [HttpPost("{requestId:guid}/reject")]
    [Authorize(Policy = ServiceRequestRoles.OperationsOrAdminPolicy)]
    public async Task<IActionResult> Reject(Guid requestId, RejectRequestDto dto)
    {
        var actorId = GetEmployeeId();
        if (actorId is null) return Unauthorized();

        var (success, error, request) = await _service.RejectAsync(requestId, dto, actorId.Value);
        if (!success) return error == "Not found" ? NotFound() : BadRequest(error);
        return Ok(request);
    }

    [HttpGet("{requestId:guid}/history")]
    public async Task<IActionResult> GetHistory(Guid requestId)
        => Ok(await _service.GetHistoryAsync(requestId));

    private Guid? GetEmployeeId()
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Guid.TryParse(value, out var id) && id != Guid.Empty ? id : null;
    }
}