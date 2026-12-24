using System.ComponentModel.DataAnnotations;
using Customer.API.Models.Enums;

namespace Customer.API.DTOs.Addresses;

/// <summary>Replacement address details for an existing customer address.</summary>
public sealed record UpdateCustomerAddressRequest
{
    /// <summary>Address classification.</summary>
    [Required, EnumDataType(typeof(AddressType))]
    public AddressType? AddressType { get; init; }

    /// <summary>Street address line one.</summary>
    [Required, MaxLength(200)]
    public required string AddressLine1 { get; init; }

    /// <summary>Optional second street address line.</summary>
    [MaxLength(200)]
    public string? AddressLine2 { get; init; }

    /// <summary>City or locality.</summary>
    [Required, MaxLength(100)]
    public required string City { get; init; }

    /// <summary>State, province, or region.</summary>
    [Required, MaxLength(100)]
    public required string State { get; init; }

    /// <summary>Postal code.</summary>
    [Required, MaxLength(20)]
    public required string PostalCode { get; init; }

    /// <summary>Country name.</summary>
    [Required, MaxLength(100)]
    public required string Country { get; init; }

    /// <summary>Whether this address should be primary.</summary>
    public bool IsPrimary { get; init; }
}
