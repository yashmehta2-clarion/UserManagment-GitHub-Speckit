using System.Text.RegularExpressions;
using UserPortal.Web.Models;

namespace UserPortal.Web.Services;

/// <summary>
/// Validation rules shared by the add and edit operations.
/// Each method returns the first error message, or null when the input is valid.
/// </summary>
public static class UserValidator
{
    public const int MinPasswordLength = 8;
    public const int MaxFullNameLength = 100;

    private static readonly Regex UsernamePattern = new("^[a-zA-Z0-9._-]{3,30}$");
    private static readonly Regex EmailPattern = new(@"^[^@\s]+@[^@\s]+\.[^@\s]+$");

    public static string? ValidateProfile(UserInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        if (string.IsNullOrWhiteSpace(input.Username))
        {
            return "Username is required.";
        }

        if (!UsernamePattern.IsMatch(input.Username.Trim()))
        {
            return "Username must be 3-30 characters using letters, digits, dot, dash or underscore.";
        }

        if (string.IsNullOrWhiteSpace(input.FullName))
        {
            return "Full name is required.";
        }

        if (input.FullName.Trim().Length > MaxFullNameLength)
        {
            return $"Full name must be {MaxFullNameLength} characters or fewer.";
        }

        if (string.IsNullOrWhiteSpace(input.Email) || !EmailPattern.IsMatch(input.Email.Trim()))
        {
            return "Enter a valid email address.";
        }

        return Enum.IsDefined(input.Role) ? null : "Select a valid role.";
    }

    public static string? ValidatePassword(string? password)
    {
        if (string.IsNullOrEmpty(password) || password.Length < MinPasswordLength)
        {
            return $"Password must be at least {MinPasswordLength} characters.";
        }

        bool isStrong = password.Any(char.IsUpper) && password.Any(char.IsLower) && password.Any(char.IsDigit);
        return isStrong ? null : "Password must contain an upper-case letter, a lower-case letter and a digit.";
    }
}
