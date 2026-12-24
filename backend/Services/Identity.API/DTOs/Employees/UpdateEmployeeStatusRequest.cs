using System.ComponentModel.DataAnnotations;

namespace Identity.API.DTOs.Employees;

public sealed class UpdateEmployeeStatusRequest
{
    [Required]
    public bool? IsActive { get; set; }
}
