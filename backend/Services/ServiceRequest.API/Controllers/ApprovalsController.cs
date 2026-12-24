using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ServiceRequest.API.DTOs;
using ServiceRequest.API.Interfaces;

namespace ServiceRequest.API.Controllers;

[ApiController]
[Route("api/approvals")]
[Authorize]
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
    public async Task<IActionResult> Approve(Guid requestId, ApproveRequestDto dto)
    {
        var (success, error, request) = await _service.ApproveAsync(requestId, dto);
        if (!success) return error == "Not found" ? NotFound() : BadRequest(error);
        return Ok(request);
    }

    [HttpPost("{requestId:guid}/reject")]
    public async Task<IActionResult> Reject(Guid requestId, RejectRequestDto dto)
    {
        var (success, error, request) = await _service.RejectAsync(requestId, dto);
        if (!success) return error == "Not found" ? NotFound() : BadRequest(error);
        return Ok(request);
    }

    [HttpGet("{requestId:guid}/history")]
    public async Task<IActionResult> GetHistory(Guid requestId)
        => Ok(await _service.GetHistoryAsync(requestId));
}