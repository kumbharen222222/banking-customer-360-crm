using System.Text;

namespace Banking.ApiGateway.Configuration;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";
    public const int MinimumSigningKeyBytes = 32;

    public string Issuer { get; set; } = string.Empty;
    public string Audience { get; set; } = string.Empty;
    public string SigningKey { get; set; } = string.Empty;

    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(Issuer))
        {
            throw new InvalidOperationException(
                "Jwt:Issuer must be configured (expected 'Banking360.Identity').");
        }

        if (string.IsNullOrWhiteSpace(Audience))
        {
            throw new InvalidOperationException(
                "Jwt:Audience must be configured (expected 'Banking360.Client').");
        }

        if (string.IsNullOrWhiteSpace(SigningKey) ||
            string.Equals(SigningKey.Trim(), "configure-in-user-secrets", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                "Jwt:SigningKey is missing or uses a placeholder value. Configure it via User Secrets ('dotnet user-secrets set Jwt:SigningKey ...') or the Jwt__SigningKey environment variable.");
        }

        if (Encoding.UTF8.GetByteCount(SigningKey) < MinimumSigningKeyBytes)
        {
            throw new InvalidOperationException(
                $"Jwt:SigningKey must contain at least {MinimumSigningKeyBytes} UTF-8 bytes for HS256.");
        }
    }
}
