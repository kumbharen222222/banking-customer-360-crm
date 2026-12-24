using Customer.API.DTOs.Addresses;
using Customer.API.Exceptions;
using Customer.API.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Customer.API.Controllers;

[ApiController]
[Route("api/customers/{customerId:guid}/addresses")]
[Authorize(Policy = "CustomerRead")]
public sealed class CustomerAddressesController(ICustomerAddressService addressService) : ControllerBase
{
    /// <summary>Lists a customer's addresses.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<CustomerAddressResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<CustomerAddressResponse>>> GetAll(
        Guid customerId,
        CancellationToken cancellationToken)
    {
        var addresses = await addressService.GetAllAsync(customerId, cancellationToken);
        return addresses is null ? NotFound() : Ok(addresses);
    }

    /// <summary>Gets one address belonging to a customer.</summary>
    [HttpGet("{addressId:guid}")]
    [ProducesResponseType(typeof(CustomerAddressResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CustomerAddressResponse>> GetById(
        Guid customerId,
        Guid addressId,
        CancellationToken cancellationToken)
    {
        var address = await addressService.GetByIdAsync(customerId, addressId, cancellationToken);
        return address is null ? NotFound() : Ok(address);
    }

    /// <summary>Adds an address to a customer.</summary>
    [HttpPost]
    [Authorize(Policy = "CustomerWrite")]
    [ProducesResponseType(typeof(CustomerAddressResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CustomerAddressResponse>> Create(
        Guid customerId,
        [FromBody] CreateCustomerAddressRequest request,
        CancellationToken cancellationToken)
    {
        var address = await addressService.CreateAsync(customerId, request, cancellationToken);
        return CreatedAtAction(
            nameof(GetById),
            new { customerId, addressId = address.Id },
            address);
    }

    /// <summary>Replaces an address on a customer.</summary>
    [HttpPut("{addressId:guid}")]
    [Authorize(Policy = "CustomerWrite")]
    [ProducesResponseType(typeof(CustomerAddressResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CustomerAddressResponse>> Update(
        Guid customerId,
        Guid addressId,
        [FromBody] UpdateCustomerAddressRequest request,
        CancellationToken cancellationToken)
    {
        var address = await addressService.UpdateAsync(
            customerId,
            addressId,
            request,
            cancellationToken);
        return address is null ? NotFound() : Ok(address);
    }

    /// <summary>Marks one of a customer's addresses as primary.</summary>
    [HttpPatch("{addressId:guid}/primary")]
    [Authorize(Policy = "CustomerWrite")]
    [ProducesResponseType(typeof(CustomerAddressResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CustomerAddressResponse>> SetPrimary(
        Guid customerId,
        Guid addressId,
        CancellationToken cancellationToken)
    {
        var address = await addressService.SetPrimaryAsync(customerId, addressId, cancellationToken);
        return address is null ? NotFound() : Ok(address);
    }

    /// <summary>Deletes an address from a customer.</summary>
    [HttpDelete("{addressId:guid}")]
    [Authorize(Policy = "CustomerWrite")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(
        Guid customerId,
        Guid addressId,
        CancellationToken cancellationToken)
    {
        if (!await addressService.DeleteAsync(customerId, addressId, cancellationToken))
        {
            throw new ResourceNotFoundException("Customer address not found.");
        }

        return NoContent();
    }
}
