using System.Security.Claims;
using Customer.API.DTOs.Relationships;
using Customer.API.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Customer.API.Controllers;

[ApiController]
[Route("api/customers/{customerId:guid}/relationships")]
[Authorize(Policy = "CustomerRead")]
public sealed class CustomerRelationshipsController(
    ICustomerRelationshipService relationshipService) : ControllerBase
{
    /// <summary>Gets the assignment history for a customer.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<CustomerRelationshipResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<CustomerRelationshipResponse>>> GetHistory(
        Guid customerId,
        CancellationToken cancellationToken)
    {
        var history = await relationshipService.GetHistoryAsync(customerId, cancellationToken);
        return history is null ? NotFound() : Ok(history);
    }

    /// <summary>Assigns an active Identity.API relationship manager to a customer.</summary>
    [HttpPost]
    [Authorize(Policy = "AdminOnly")]
    [ProducesResponseType(typeof(CustomerRelationshipResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<CustomerRelationshipResponse>> Assign(
        Guid customerId,
        [FromBody] AssignCustomerRelationshipRequest request,
        CancellationToken cancellationToken)
    {
        var bearerToken = Request.Headers.Authorization.ToString();
        const string prefix = "Bearer ";
        if (!bearerToken.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
        {
            return Unauthorized();
        }

        var result = await relationshipService.AssignAsync(
            customerId,
            request.RelationshipManagerId,
            GetEmployeeId(),
            bearerToken[prefix.Length..].Trim(),
            cancellationToken);

        if (!result.Created)
        {
            return Ok(result.Relationship);
        }

        return CreatedAtAction(
            nameof(GetHistory),
            new { customerId },
            result.Relationship);
    }

    /// <summary>Ends a customer's current relationship-manager assignment.</summary>
    [HttpDelete("current")]
    [Authorize(Policy = "AdminOnly")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> EndCurrent(Guid customerId, CancellationToken cancellationToken)
    {
        if (!await relationshipService.EndCurrentAsync(customerId, cancellationToken))
        {
            return NotFound();
        }

        return NoContent();
    }

    private Guid GetEmployeeId()
    {
        return Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    }
}
