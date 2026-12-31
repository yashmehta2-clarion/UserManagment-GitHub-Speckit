using UserPortal.Web.Models;

namespace UserPortal.Web.Services;

/// <summary>
/// Validation rules for creating and editing goals, shared by the goals page and
/// <see cref="GoalService"/>.
/// </summary>
public static class GoalValidator
{
    /// <summary>Longest allowed goal name, after trimming.</summary>
    public const int MaxNameLength = 100;

    /// <summary>Longest allowed description, after trimming.</summary>
    public const int MaxDescriptionLength = 500;

    /// <summary>
    /// Checks every field and returns at most one error per field.
    /// </summary>
    /// <param name="input">The form values.</param>
    /// <param name="today">The user's local date; expiry dates before it are rejected.</param>
    /// <returns>The errors, or an empty list when the input is valid.</returns>
    public static IReadOnlyList<GoalFieldError> Validate(GoalInput input, DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(input);

        List<GoalFieldError> errors = [];

        string name = (input.Name ?? string.Empty).Trim();
        if (name.Length == 0)
        {
            errors.Add(new GoalFieldError(nameof(GoalInput.Name), "Enter a goal name."));
        }
        else if (name.Length > MaxNameLength)
        {
            errors.Add(new GoalFieldError(nameof(GoalInput.Name), $"Goal name must be {MaxNameLength} characters or fewer."));
        }

        if ((input.Description?.Trim().Length ?? 0) > MaxDescriptionLength)
        {
            errors.Add(new GoalFieldError(nameof(GoalInput.Description), $"Description must be {MaxDescriptionLength} characters or fewer."));
        }

        if (input.ExpiryDate is not DateOnly expiry)
        {
            errors.Add(new GoalFieldError(nameof(GoalInput.ExpiryDate), "Choose an expiry date."));
        }
        else if (expiry < today)
        {
            errors.Add(new GoalFieldError(nameof(GoalInput.ExpiryDate), "Expiry date can't be in the past."));
        }

        return errors;
    }
}

/// <summary>
/// A validation problem with one form field.
/// </summary>
/// <param name="Field">The <see cref="GoalInput"/> property name.</param>
/// <param name="Message">The message to show next to the field.</param>
public sealed record GoalFieldError(string Field, string Message);
