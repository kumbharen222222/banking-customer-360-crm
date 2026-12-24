using Identity.API.DTOs.Employees;

namespace Identity.API.DTOs.Auth;

public class LoginResponse
{
    public string AccessToken { get; set; } = string.Empty;

    public string TokenType { get; set; } = "Bearer";

    public int ExpiresIn { get; set; }

    public EmployeeResponse Employee { get; set; } = null!;
}