using System.ComponentModel.DataAnnotations;

namespace Customer.API.DTOs.Customers;

/// <summary>Customer profile fields accepted when registering a customer.</summary>
public sealed record CreateCustomerRequest
{
    /// <summary>Customer's given name.</summary>
    [Required, MaxLength(100)]
    public required string FirstName { get; init; }

    /// <summary>Customer's family name.</summary>
    [Required, MaxLength(100)]
    public required string LastName { get; init; }

    /// <summary>Contact email, normalized to lowercase by the service.</summary>
    [Required, EmailAddress, MaxLength(256)]
    public required string Email { get; init; }

    /// <summary>Contact phone number, normalized to an optional plus sign and digits.</summary>
    [Required, MaxLength(32)]
    public required string PhoneNumber { get; init; }

    /// <summary>Date of birth.</summary>
    [Required]
    public DateOnly? DateOfBirth { get; init; }
}
