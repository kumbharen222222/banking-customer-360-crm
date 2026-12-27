using System.ComponentModel.DataAnnotations;
using Customer.API.Models.Enums;

namespace Customer.API.DTOs.Common;

/// <summary>Search, filter, and pagination options for customers.</summary>
public sealed record CustomerQueryParameters
{
    /// <summary>Matches customer number, name, email, or phone.</summary>
    [MaxLength(200)]
    public string? Search { get; init; }

    /// <summary>Optional status filter.</summary>
    [EnumDataType(typeof(CustomerStatus))]
    public CustomerStatus? Status { get; init; }

    /// <summary>One-based result page.</summary>
    [Range(1, 1000000)]
    public int Page { get; init; } = 1;

    /// <summary>Requested page size, limited to 100.</summary>
    [Range(1, 100)]
    public int PageSize { get; init; } = 10;
}
