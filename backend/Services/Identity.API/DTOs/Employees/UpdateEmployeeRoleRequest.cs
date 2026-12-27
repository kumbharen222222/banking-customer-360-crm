using System.ComponentModel.DataAnnotations;
using Identity.API.Models.Enums;

namespace Identity.API.DTOs.Employees;

public sealed class UpdateEmployeeRoleRequest
{
    [Required]
    [EnumDataType(typeof(EmployeeRole))]
    public EmployeeRole? Role { get; set; }
}
