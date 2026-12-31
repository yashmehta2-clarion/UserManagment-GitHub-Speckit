using UserPortal.Web.Models;

namespace UserPortal.Web.Services;

/// <summary>
/// How much attention a goal needs on the board.
/// </summary>
public enum GoalUrgency
{
    /// <summary>No highlight.</summary>
    Normal,

    /// <summary>Expires today or within the next <see cref="GoalDisplay.DueSoonDays"/> days.</summary>
    DueSoon,

    /// <summary>Active and past its expiry date.</summary>
    Overdue
}

/// <summary>
/// Formatting helpers for goal cards.
/// </summary>
public static class GoalDisplay
{
    /// <summary>Goals with this many days left or fewer are highlighted as due soon.</summary>
    public const int DueSoonDays = 2;

    /// <summary>
    /// Formats an expiry date, in the same style as other dates in the app.
    /// </summary>
    /// <param name="date">The date to format.</param>
    /// <returns>The formatted date.</returns>
    public static string FormatDate(DateOnly date) => date.ToString("dd MMM yyyy");

    /// <summary>
    /// Formats a UTC timestamp as a local date.
    /// </summary>
    /// <param name="utc">The UTC time.</param>
    /// <returns>The formatted local date.</returns>
    public static string FormatDate(DateTime utc) => UserDisplay.FormatDate(utc);

    /// <summary>
    /// Works out how urgent a goal is.
    /// </summary>
    /// <param name="goal">The goal.</param>
    /// <param name="today">The user's local date.</param>
    /// <returns>The urgency; completed goals are always <see cref="GoalUrgency.Normal"/>.</returns>
    public static GoalUrgency Urgency(Goal goal, DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(goal);

        if (goal.Status == GoalStatus.Completed)
        {
            return GoalUrgency.Normal;
        }

        int daysLeft = goal.DaysLeft(today);
        return daysLeft switch
        {
            < 0 => GoalUrgency.Overdue,
            <= DueSoonDays => GoalUrgency.DueSoon,
            _ => GoalUrgency.Normal
        };
    }

    /// <summary>
    /// The text label for a goal's urgency, so the meaning does not rely on colour alone.
    /// </summary>
    /// <param name="goal">The goal.</param>
    /// <param name="today">The user's local date.</param>
    /// <returns>A label such as "Due tomorrow" or "Overdue by 3 days", or empty.</returns>
    public static string DueLabel(Goal goal, DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(goal);

        int daysLeft = goal.DaysLeft(today);
        return Urgency(goal, today) switch
        {
            GoalUrgency.Overdue => -daysLeft == 1 ? "Overdue by 1 day" : $"Overdue by {-daysLeft} days",
            GoalUrgency.DueSoon => daysLeft switch
            {
                0 => "Due today",
                1 => "Due tomorrow",
                _ => $"Due in {daysLeft} days"
            },
            _ => string.Empty
        };
    }

    /// <summary>
    /// The extra CSS class for a goal card.
    /// </summary>
    /// <param name="urgency">The goal's urgency.</param>
    /// <returns>The card modifier class, or empty.</returns>
    public static string UrgencyCss(GoalUrgency urgency) => urgency switch
    {
        GoalUrgency.DueSoon => "goal-card--due-soon",
        GoalUrgency.Overdue => "goal-card--overdue",
        _ => string.Empty
    };

    /// <summary>
    /// The CSS class for a goal's urgency badge.
    /// </summary>
    /// <param name="urgency">The goal's urgency.</param>
    /// <returns>The badge class, or empty.</returns>
    public static string BadgeCss(GoalUrgency urgency) => urgency switch
    {
        GoalUrgency.DueSoon => "badge-due-soon",
        GoalUrgency.Overdue => "badge-overdue",
        _ => string.Empty
    };
}
