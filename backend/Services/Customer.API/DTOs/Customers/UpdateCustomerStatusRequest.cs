using System.ComponentModel.DataAnnotations;
using Customer.API.Models.Enums;

namespace Customer.API.DTOs.Customers;

/// <summary>Requested customer status transition.</summary>
public sealed record UpdateCustomerStatusRequest
{
    /// <summary>New customer status.</summary>
    [Required, EnumDataType(typeof(CustomerStatus))]
    public CustomerStatus? Status { get; init; }
}
