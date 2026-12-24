using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Complaint.API.Configuration;
using Complaint.API.DTOs;
using Complaint.API.Interfaces;
using Complaint.API.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Complaint.API.Controllers;

[ApiController]
[Route("api/complaints")]
[Authorize(Roles = ComplaintRoles.All)]
[Produces("application/json")]
public sealed class ComplaintsController(IComplaintService complaintService) : ControllerBase
{
    /// <summary>Returns a filtered, paginated complaint list.</summary>
    [HttpGet]
    [ProducesResponseType<ComplaintListResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ComplaintListResponse>> GetAll(
        CancellationToken cancellationToken,
        [FromQuery, Range(1, int.MaxValue)] int page = 1,
        [FromQuery, Range(1, 100)] int pageSize = 20,
        [FromQuery, StringLength(200)] string? search = null,
        [FromQuery] Guid? customerId = null,
        [FromQuery] ComplaintStatus? status = null,
        [FromQuery] ComplaintPriority? priority = null,
        [FromQuery, StringLength(100)] string? category = null,
        [FromQuery, StringLength(200)] string? assignedTo = null,
        [FromQuery] DateTimeOffset? createdFromUtc = null,
        [FromQuery] DateTimeOffset? createdToUtc = null,
        [FromQuery] bool? overdue = null)
    {
        var scope = GetAssignedToScope();
        if (scope.ActorMissing)
        {
            return Unauthorized();
        }

        var result = await complaintService.GetAllAsync(
            BuildQuery(page, pageSize, search, customerId, status, priority, category, assignedTo, createdFromUtc, createdToUtc, overdue),
            scope.AssignedToUserId,
            cancellationToken);
        return Ok(result);
    }

    /// <summary>Returns complaint details and audit history.</summary>
    [HttpGet("{complaintId:guid}")]
    [ProducesResponseType<ComplaintDetailResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ComplaintDetailResponse>> GetById(
        Guid complaintId,
        CancellationToken cancellationToken)
    {
        var scope = GetAssignedToScope();
        if (scope.ActorMissing)
        {
            return Unauthorized();
        }

        var result = await complaintService.GetByIdAsync(complaintId, scope.AssignedToUserId, cancellationToken);
        return result is null ? NotFound() : Ok(result);
    }

    /// <summary>Returns the complaints visible to the caller for one customer.</summary>
    [HttpGet("customers/{customerId:guid}")]
    [ProducesResponseType<ComplaintListResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ComplaintListResponse>> GetForCustomer(
        Guid customerId,
        CancellationToken cancellationToken,
        [FromQuery, Range(1, int.MaxValue)] int page = 1,
        [FromQuery, Range(1, 100)] int pageSize = 20,
        [FromQuery] ComplaintStatus? status = null,
        [FromQuery] ComplaintPriority? priority = null,
        [FromQuery] DateTimeOffset? createdFromUtc = null,
        [FromQuery] DateTimeOffset? createdToUtc = null,
        [FromQuery] bool? overdue = null)
    {
        var scope = GetAssignedToScope();
        if (scope.ActorMissing)
        {
            return Unauthorized();
        }

        var result = await complaintService.GetForCustomerAsync(
            customerId,
            BuildQuery(page, pageSize, null, customerId, status, priority, null, null, createdFromUtc, createdToUtc, overdue),
            scope.AssignedToUserId,
            Request.Headers.Authorization.ToString(),
            cancellationToken);
        return Ok(result);
    }

    /// <summary>Registers a complaint and returns its resource location.</summary>
    [HttpPost]
    [Authorize(Roles = ComplaintRoles.AgentsSupervisorsAdministrators)]
    [ProducesResponseType<ComplaintDetailResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ComplaintDetailResponse>> Create(
        CreateComplaintRequest request,
        CancellationToken cancellationToken)
    {
        var actorId = GetActorId();
        if (actorId is null)
        {
            return Unauthorized();
        }

        var response = await complaintService.CreateAsync(
            request,
            actorId,
            Request.Headers.Authorization.ToString(),
            cancellationToken);
        return CreatedAtAction(nameof(GetById), new { complaintId = response.ComplaintId }, response);
    }

    /// <summary>Assigns or reassigns a complaint to an employee.</summary>
    [HttpPut("{complaintId:guid}/assignment")]
    [Authorize(Roles = ComplaintRoles.SupervisorsAdministrators)]
    [ProducesResponseType<ComplaintDetailResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ComplaintDetailResponse>> Assign(
        Guid complaintId,
        AssignComplaintRequest request,
        CancellationToken cancellationToken)
    {
        var actorId = GetActorId();
        if (actorId is null)
        {
            return Unauthorized();
        }

        var response = await complaintService.AssignAsync(complaintId, request, actorId, cancellationToken);
        return response is null ? NotFound() : Ok(response);
    }

    /// <summary>Changes complaint priority and recalculates its SLA due time.</summary>
    [HttpPut("{complaintId:guid}/priority")]
    [Authorize(Roles = ComplaintRoles.SupervisorsAdministrators)]
    [ProducesResponseType<ComplaintDetailResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ComplaintDetailResponse>> ChangePriority(
        Guid complaintId,
        ChangeComplaintPriorityRequest request,
        CancellationToken cancellationToken)
    {
        var actorId = GetActorId();
        if (actorId is null)
        {
            return Unauthorized();
        }

        var response = await complaintService.ChangePriorityAsync(complaintId, request, actorId, cancellationToken);
        return response is null ? NotFound() : Ok(response);
    }

    /// <summary>Advances an assigned complaint to work in progress or closes a resolved complaint.</summary>
    [HttpPut("{complaintId:guid}/status")]
    [Authorize(Roles = ComplaintRoles.AgentsSupervisorsAdministrators)]
    [ProducesResponseType<ComplaintDetailResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ComplaintDetailResponse>> ChangeStatus(
        Guid complaintId,
        ChangeComplaintStatusRequest request,
        CancellationToken cancellationToken)
    {
        var actorId = GetActorId();
        if (actorId is null)
        {
            return Unauthorized();
        }

        var canClose = User.IsInRole(ComplaintRoles.OperationsOfficer) ||
                       User.IsInRole(ComplaintRoles.Admin);
        if (request.Status == ComplaintStatus.Closed && !canClose)
        {
            return Forbid();
        }

        var response = await complaintService.ChangeStatusAsync(
            complaintId,
            request,
            actorId,
            canClose,
            cancellationToken);
        return response is null ? NotFound() : Ok(response);
    }

    /// <summary>Adds an auditable note to a complaint.</summary>
    [HttpPost("{complaintId:guid}/notes")]
    [Authorize(Roles = ComplaintRoles.AgentsSupervisorsAdministrators)]
    [ProducesResponseType<ComplaintDetailResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ComplaintDetailResponse>> AddNote(
        Guid complaintId,
        AddComplaintNoteRequest request,
        CancellationToken cancellationToken)
    {
        var actorId = GetActorId();
        if (actorId is null)
        {
            return Unauthorized();
        }

        var response = await complaintService.AddNoteAsync(
            complaintId,
            request,
            actorId,
            CanViewAllComplaints(),
            cancellationToken);
        return response is null ? NotFound() : Ok(response);
    }

    /// <summary>Records resolution details and moves an in-progress complaint to Resolved.</summary>
    [HttpPost("{complaintId:guid}/resolution")]
    [Authorize(Roles = ComplaintRoles.AgentsSupervisorsAdministrators)]
    [ProducesResponseType<ComplaintDetailResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ComplaintDetailResponse>> Resolve(
        Guid complaintId,
        ResolveComplaintRequest request,
        CancellationToken cancellationToken)
    {
        var actorId = GetActorId();
        if (actorId is null)
        {
            return Unauthorized();
        }

        var response = await complaintService.ResolveAsync(
            complaintId,
            request,
            actorId,
            CanViewAllComplaints(),
            cancellationToken);
        return response is null ? NotFound() : Ok(response);
    }

    /// <summary>Returns complaint totals for supervisory workload and SLA monitoring.</summary>
    [HttpGet("dashboard")]
    [Authorize(Roles = ComplaintRoles.SupervisorsManagersAdministrators)]
    [ProducesResponseType<ComplaintDashboardResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ComplaintDashboardResponse>> GetDashboard(
        CancellationToken cancellationToken)
    {
        var response = await complaintService.GetDashboardAsync(null, cancellationToken);
        return Ok(response);
    }

    /// <summary>Returns active complaint categories.</summary>
    [HttpGet("categories")]
    [ProducesResponseType<IReadOnlyList<ComplaintCategoryResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ComplaintCategoryResponse>>> GetCategories(
        CancellationToken cancellationToken)
    {
        var response = await complaintService.GetCategoriesAsync(cancellationToken);
        return Ok(response);
    }

    private bool CanViewAllComplaints() =>
        User.IsInRole(ComplaintRoles.OperationsOfficer) ||
        User.IsInRole(ComplaintRoles.RelationshipManager) ||
        User.IsInRole(ComplaintRoles.Admin);

    private (string? AssignedToUserId, bool ActorMissing) GetAssignedToScope()
    {
        if (CanViewAllComplaints())
        {
            return (null, false);
        }

        var actorId = GetActorId();
        return (actorId, actorId is null);
    }

    private string? GetActorId() =>
        User.FindFirstValue(ClaimTypes.NameIdentifier) ??
        User.FindFirstValue("sub");

    private static ComplaintListQuery BuildQuery(
        int page,
        int pageSize,
        string? search,
        Guid? customerId,
        ComplaintStatus? status,
        ComplaintPriority? priority,
        string? category,
        string? assignedTo,
        DateTimeOffset? createdFromUtc,
        DateTimeOffset? createdToUtc,
        bool? overdue) =>
        new(
            page,
            pageSize,
            search,
            customerId,
            status,
            priority,
            category,
            assignedTo,
            createdFromUtc,
            createdToUtc,
            overdue);
}
