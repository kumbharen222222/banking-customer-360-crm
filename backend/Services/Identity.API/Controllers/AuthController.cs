using Identity.API.DTOs.Auth;
using Identity.API.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Microsoft.AspNetCore.RateLimiting;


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
    [EnableRateLimiting("login")]
    public async Task<IActionResult> Login(
        [FromBody] LoginRequest request,
        CancellationToken cancellationToken)
    {
        var response = await _authService.LoginAsync(
            request,
            cancellationToken);

        if (response is null)
        {
            return Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                title: "Invalid email or password.");
        }

        return Ok(response);
    }

    [HttpPost("change-password")]
    [Authorize]
    public async Task<IActionResult> ChangePassword(
        [FromBody] ChangePasswordRequest request,
        CancellationToken cancellationToken)
    {
        var employeeIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(employeeIdClaim, out var employeeId))
        {
            return Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                title: "The access token is invalid.");
        }

        await _authService.ChangePasswordAsync(
            employeeId,
            request.CurrentPassword,
            request.NewPassword,
            cancellationToken);

        return NoContent();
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
        return Problem(
            statusCode: StatusCodes.Status401Unauthorized,
            title: "The access token is invalid.");
    }

    var employee = await _authService.GetCurrentEmployeeAsync(
        employeeId,
        cancellationToken);

    if (employee is null)
    {
        return Problem(
            statusCode: StatusCodes.Status401Unauthorized,
            title: "Employee account is unavailable.");
    }

    return Ok(employee);
}
}