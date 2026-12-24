using System.Security.Claims;
using System.Globalization;
using Identity.API.DTOs.Employees;
using Identity.API.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Identity.API.Controllers;

[ApiController]
[Route("api/employees")]
[Authorize(Policy = "AdminOnly")]
public sealed class EmployeesController : ControllerBase
{
    private readonly IEmployeeService _employeeService;

    public EmployeesController(IEmployeeService employeeService)
    {
        _employeeService = employeeService;
    }

    [HttpPost]
    public async Task<IActionResult> Create(
        [FromBody] CreateEmployeeRequest request,
        CancellationToken cancellationToken)
    {
        var employee = await _employeeService.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = employee.Id }, employee);
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] EmployeeQueryParameters parameters,
        CancellationToken cancellationToken)
    {
        var employees = await _employeeService.GetAllAsync(parameters, cancellationToken);
        return Ok(employees);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var employee = await _employeeService.GetByIdAsync(id, cancellationToken);
        return employee is null
            ? Problem(statusCode: StatusCodes.Status404NotFound, title: "Employee not found.")
            : Ok(employee);
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(
        Guid id,
        [FromBody] UpdateEmployeeRequest request,
        CancellationToken cancellationToken)
    {
        var employee = await _employeeService.UpdateAsync(id, request, cancellationToken);
        return employee is null
            ? Problem(statusCode: StatusCodes.Status404NotFound, title: "Employee not found.")
            : Ok(employee);
    }

    [HttpPatch("{id:guid}/role")]
    public async Task<IActionResult> UpdateRole(
        Guid id,
        [FromBody] UpdateEmployeeRoleRequest request,
        CancellationToken cancellationToken)
    {
        var requester = GetCurrentAdministrator();
        if (requester is null)
        {
            return Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                title: "The access token is invalid.");
        }

        var employee = await _employeeService.UpdateRoleAsync(
            id,
            request.Role!.Value,
            requester.Value.EmployeeId,
            requester.Value.TokenVersion,
            cancellationToken);

        return employee is null
            ? Problem(statusCode: StatusCodes.Status404NotFound, title: "Employee not found.")
            : Ok(employee);
    }

    [HttpPatch("{id:guid}/status")]
    public async Task<IActionResult> UpdateStatus(
        Guid id,
        [FromBody] UpdateEmployeeStatusRequest request,
        CancellationToken cancellationToken)
    {
        var requester = GetCurrentAdministrator();
        if (requester is null)
        {
            return Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                title: "The access token is invalid.");
        }

        var employee = await _employeeService.UpdateStatusAsync(
            id,
            request.IsActive!.Value,
            requester.Value.EmployeeId,
            requester.Value.TokenVersion,
            cancellationToken);

        return employee is null
            ? Problem(statusCode: StatusCodes.Status404NotFound, title: "Employee not found.")
            : Ok(employee);
    }

    private (Guid EmployeeId, int TokenVersion)? GetCurrentAdministrator()
    {
        return Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var employeeId) &&
               int.TryParse(
                   User.FindFirstValue("tokenVersion"),
                   NumberStyles.None,
                   CultureInfo.InvariantCulture,
                   out var tokenVersion)
            ? (employeeId, tokenVersion)
            : null;
    }
}
