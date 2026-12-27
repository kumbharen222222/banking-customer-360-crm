using System.ComponentModel.DataAnnotations;

namespace Identity.API.DTOs.Auth;

public sealed class ChangePasswordRequest
{
    [Required]
    [MaxLength(256)]
    public string CurrentPassword { get; set; } = string.Empty;

    [Required]
    [MinLength(12)]
    [MaxLength(256)]
    public string NewPassword { get; set; } = string.Empty;
}
