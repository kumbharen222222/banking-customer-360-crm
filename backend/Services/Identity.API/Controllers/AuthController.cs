using Identity.API.DTOs.Auth;
using Identity.API.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;


namespace Identity.API.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService)
    {
        _authService = authService;
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login(
        [FromBody] LoginRequest request,
        CancellationToken cancellationToken)
    {
        var response = await _authService.LoginAsync(
            request,
            cancellationToken);

        if (response is null)
        {
            return Unauthorized(new
            {
                Message = "Invalid email or password."
            });
        }

        return Ok(response);
    }

    [HttpGet("me")]
[Authorize]
public async Task<IActionResult> Me(
    CancellationToken cancellationToken)
{
    var employeeIdClaim = User.FindFirstValue(
        ClaimTypes.NameIdentifier);

    if (!Guid.TryParse(employeeIdClaim, out var employeeId))
    {
        return Unauthorized();
    }

    var employee = await _authService.GetCurrentEmployeeAsync(
        employeeId,
        cancellationToken);

    if (employee is null)
    {
        return Unauthorized(new
        {
            Message = "Employee account is unavailable."
        });
    }

    return Ok(employee);
}
}