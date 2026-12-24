using Identity.API.Models.Enums;

namespace Identity.API.DTOs.Employees;

public class EmployeeResponse
{
    public Guid Id { get; set; }

    public string EmployeeCode { get; set; } = string.Empty;

    public string FullName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public EmployeeRole Role { get; set; }

    public bool IsActive { get; set; }
}