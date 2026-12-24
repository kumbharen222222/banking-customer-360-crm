using System.ComponentModel.DataAnnotations;
using Identity.API.Models.Enums;

namespace Identity.API.DTOs.Employees;

public class CreateEmployeeRequest
{
    [Required]
    [MaxLength(30)]
    public string EmployeeCode { get; set; } = string.Empty;

    [Required]
    [MaxLength(150)]
    public string FullName { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    [MaxLength(256)]
    public string Email { get; set; } = string.Empty;

    [Required]
    [MinLength(12)]
    [MaxLength(256)]
    public string Password { get; set; } = string.Empty;

    [Required]
    [EnumDataType(typeof(EmployeeRole))]
    public EmployeeRole? Role { get; set; }
}