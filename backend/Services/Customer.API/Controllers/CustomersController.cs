using System.Security.Claims;
using Customer.API.DTOs.Common;
using Customer.API.DTOs.Customers;
using Customer.API.Interfaces;
using Customer.API.Models.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Customer.API.Controllers;

[ApiController]
[Route("api/customers")]
[Authorize(Policy = "CustomerRead")]
public sealed class CustomersController(ICustomerService customerService) : ControllerBase
{
    /// <summary>Searches and paginates customer profiles.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResponse<CustomerListItemResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResponse<CustomerListItemResponse>>> Search(
        [FromQuery] CustomerQueryParameters parameters,
        CancellationToken cancellationToken)
    {
        return Ok(await customerService.SearchAsync(parameters, cancellationToken));
    }

    /// <summary>Creates a customer profile.</summary>
    [HttpPost]
    [Authorize(Policy = "CustomerWrite")]
    [ProducesResponseType(typeof(CustomerResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CustomerResponse>> Create(
        [FromBody] CreateCustomerRequest request,
        CancellationToken cancellationToken)
    {
        var response = await customerService.CreateAsync(
            request,
            GetEmployeeId(),
            cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = response.Id }, response);
    }

    /// <summary>Gets a customer profile and its addresses.</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(CustomerResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CustomerResponse>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var response = await customerService.GetByIdAsync(id, cancellationToken);
        return response is null ? NotFound() : Ok(response);
    }

    /// <summary>Updates customer profile fields.</summary>
    [HttpPut("{id:guid}")]
    [Authorize(Policy = "CustomerWrite")]
    [ProducesResponseType(typeof(CustomerResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CustomerResponse>> Update(
        Guid id,
        [FromBody] UpdateCustomerRequest request,
        CancellationToken cancellationToken)
    {
        var response = await customerService.UpdateAsync(
            id,
            request,
            GetEmployeeId(),
            cancellationToken);
        return response is null ? NotFound() : Ok(response);
    }

    /// <summary>Activates or deactivates a customer profile.</summary>
    [HttpPatch("{id:guid}/status")]
    [Authorize(Policy = "CustomerStatusManagement")]
    [ProducesResponseType(typeof(CustomerResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CustomerResponse>> UpdateStatus(
        Guid id,
        [FromBody] UpdateCustomerStatusRequest request,
        CancellationToken cancellationToken)
    {
        var response = await customerService.UpdateStatusAsync(
            id,
            request.Status!.Value,
            GetEmployeeId(),
            cancellationToken);
        return response is null ? NotFound() : Ok(response);
    }

    /// <summary>Gets customer-owned dashboard information.</summary>
    [HttpGet("{id:guid}/dashboard")]
    [ProducesResponseType(typeof(CustomerDashboardResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CustomerDashboardResponse>> GetDashboard(
        Guid id,
        CancellationToken cancellationToken)
    {
        var response = await customerService.GetDashboardAsync(id, cancellationToken);
        return response is null ? NotFound() : Ok(response);
    }

    /// <summary>Gets aggregate customer counts for the dashboard.</summary>
    [HttpGet("dashboard/summary")]
    [ProducesResponseType(typeof(CustomerDashboardSummaryResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<CustomerDashboardSummaryResponse>> GetDashboardSummary(
        CancellationToken cancellationToken)
    {
        return Ok(await customerService.GetDashboardSummaryAsync(cancellationToken));
    }

    private Guid GetEmployeeId()
    {
        return Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    }
}
