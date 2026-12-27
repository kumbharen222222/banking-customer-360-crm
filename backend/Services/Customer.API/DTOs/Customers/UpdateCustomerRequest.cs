using System.ComponentModel.DataAnnotations;

namespace Customer.API.DTOs.Customers;

/// <summary>Editable customer profile fields.</summary>
public sealed record UpdateCustomerRequest
{
    /// <summary>Customer's given name.</summary>
    [Required, MaxLength(100)]
    public required string FirstName { get; init; }

    /// <summary>Customer's family name.</summary>
    [Required, MaxLength(100)]
    public required string LastName { get; init; }

    /// <summary>Contact email.</summary>
    [Required, EmailAddress, MaxLength(256)]
    public required string Email { get; init; }

    /// <summary>Contact phone number.</summary>
    [Required, MaxLength(32)]
    public required string PhoneNumber { get; init; }

    /// <summary>Date of birth.</summary>
    [Required]
    public DateOnly? DateOfBirth { get; init; }
}
