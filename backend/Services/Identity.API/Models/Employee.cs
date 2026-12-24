using Identity.API.Models.Enums;

namespace Identity.API.Models;

public class Employee
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string EmployeeCode { get; set; } = string.Empty;

    public string FullName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string PasswordHash { get; set; } = string.Empty;

    public EmployeeRole Role { get; set; }

    public bool IsActive { get; set; } = true;

    public int TokenVersion { get; set; } = 0;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAt { get; set; }
}