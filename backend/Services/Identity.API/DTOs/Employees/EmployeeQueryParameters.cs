using System.ComponentModel.DataAnnotations;
using Identity.API.Models.Enums;

namespace Identity.API.DTOs.Employees;

public class EmployeeQueryParameters
{
    [MaxLength(150)]
    public string? Search { get; set; }

    [EnumDataType(typeof(EmployeeRole))]
    public EmployeeRole? Role { get; set; }

    public bool? IsActive { get; set; }

    [Range(1, 1000000)]
    public int Page { get; set; } = 1;

    [Range(1, 100)]
    public int PageSize { get; set; } = 10;
}