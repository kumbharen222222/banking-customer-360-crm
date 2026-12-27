using System.ComponentModel.DataAnnotations;
using System.Text;

namespace Customer.API.Services;

internal static class CustomerInputNormalizer
{
    public static string NormalizeName(string value, string fieldName)
    {
        var normalized = value.Trim();
        if (normalized.Length == 0)
        {
            throw new ValidationException($"{fieldName} is required.");
        }

        return normalized;
    }

    public static string NormalizeEmail(string value)
    {
        var normalized = value.Trim().ToLowerInvariant();
        if (normalized.Length == 0 ||
            !new EmailAddressAttribute().IsValid(normalized))
        {
            throw new ValidationException("A valid email address is required.");
        }

        return normalized;
    }

    public static string NormalizePhoneNumber(string value)
    {
        var input = value.Trim();
        var hasLeadingPlus = input.StartsWith('+');
        var digits = new StringBuilder(input.Length);

        for (var index = 0; index < input.Length; index++)
        {
            var character = input[index];
            if (character is >= '0' and <= '9')
            {
                digits.Append(character);
            }
            else if (character == '+' && index == 0)
            {
                continue;
            }
            else if (char.IsWhiteSpace(character) || character is '-' or '(' or ')' or '.')
            {
                continue;
            }
            else
            {
                throw new ValidationException("The phone number contains an unsupported character.");
            }
        }

        if (digits.Length is < 7 or > 15)
        {
            throw new ValidationException("The phone number must contain between 7 and 15 digits.");
        }

        return hasLeadingPlus ? $"+{digits}" : digits.ToString();
    }

    public static void ValidateDateOfBirth(DateOnly? dateOfBirth)
    {
        if (dateOfBirth is null ||
            dateOfBirth.Value == DateOnly.MinValue ||
            dateOfBirth.Value > DateOnly.FromDateTime(DateTime.UtcNow))
        {
            throw new ValidationException("Date of birth must be a valid date that is not in the future.");
        }
    }

    public static DateTimeOffset AsUtcOffset(DateTime value)
    {
        return new DateTimeOffset(DateTime.SpecifyKind(value, DateTimeKind.Utc));
    }
}
