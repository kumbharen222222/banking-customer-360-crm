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

        return CreatedAtAction(
    nameof(GetById),
    new { id = employee.Id },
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

[HttpGet]
public async Task<IActionResult> GetAll(
    [FromQuery] EmployeeQueryParameters parameters,
    CancellationToken cancellationToken)
{
    var employees = await _employeeService.GetAllAsync(
        parameters,
        cancellationToken);

    return Ok(employees);
}
[HttpGet("{id:guid}")]
public async Task<IActionResult> GetById(
    Guid id,
    CancellationToken cancellationToken)
{
    var employee = await _employeeService.GetByIdAsync(
        id,
        cancellationToken);

    if (employee is null)
    {
        return NotFound(new
        {
            Message = "Employee not found."
        });
    }

    return Ok(employee);
}

[HttpPut("{id:guid}")]
public async Task<IActionResult> Update(
    Guid id,
    [FromBody] UpdateEmployeeRequest request,
    CancellationToken cancellationToken)
{
    try
    {
        var employee = await _employeeService.UpdateAsync(
            id,
            request,
            cancellationToken);

        if (employee is null)
        {
            return NotFound(new
            {
                Message = "Employee not found."
            });
        }

        return Ok(employee);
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