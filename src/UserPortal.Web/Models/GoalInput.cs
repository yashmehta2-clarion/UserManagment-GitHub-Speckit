namespace UserPortal.Web.Models;

/// <summary>
/// Values from the create and edit goal form.
/// </summary>
public sealed class GoalInput
{
    /// <summary>The goal name as typed.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>The description as typed, or null.</summary>
    public string? Description { get; set; }

    /// <summary>The chosen expiry date, or null when none was entered.</summary>
    public DateOnly? ExpiryDate { get; set; }

    /// <summary>
    /// Creates form values from an existing goal, for editing.
    /// </summary>
    /// <param name="goal">The goal to edit.</param>
    /// <returns>A new input filled with the goal's details.</returns>
    public static GoalInput FromGoal(Goal goal)
    {
        ArgumentNullException.ThrowIfNull(goal);

        return new GoalInput
        {
            Name = goal.Name,
            Description = goal.Description,
            ExpiryDate = goal.ExpiryDate
        };
    }
}
