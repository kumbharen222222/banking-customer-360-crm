using Identity.API.DTOs.Employees;
using Identity.API.Exceptions;
using Identity.API.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Identity.API.Controllers;

[ApiController]
[Route("api/employees")]
[Authorize(Policy = "AdminOnly")]
public class EmployeesController : ControllerBase
{
    private readonly IEmployeeService _employeeService;

    public EmployeesController(
        IEmployeeService employeeService)
    {
        _employeeService = employeeService;
    }

    [HttpPost]
    public async Task<IActionResult> Create(
        [FromBody] CreateEmployeeRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var employee = await _employeeService.CreateAsync(
                request,
                cancellationToken);

            return Created(
                $"/api/employees/{employee.Id}",
                employee);
        }
        catch (ConflictException ex)
        {
            return Conflict(new
            {
                Message = ex.Message
            });
        }
    }
}