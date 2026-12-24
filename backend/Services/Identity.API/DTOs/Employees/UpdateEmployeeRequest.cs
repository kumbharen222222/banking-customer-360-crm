using System.ComponentModel.DataAnnotations;

namespace Identity.API.DTOs.Employees;

public class UpdateEmployeeRequest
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
}