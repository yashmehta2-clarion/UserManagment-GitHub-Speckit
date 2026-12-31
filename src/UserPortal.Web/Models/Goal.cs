namespace UserPortal.Web.Models;

/// <summary>
/// A personal goal owned by one User account, stored in the browser's localStorage.
/// </summary>
public sealed class Goal
{
    /// <summary>Unique id, set when the goal is created.</summary>
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>The <see cref="User.Id"/> of the account that owns the goal.</summary>
    public Guid OwnerId { get; set; }

    /// <summary>The goal's name (1–100 characters, trimmed).</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Optional description (up to 500 characters), or null.</summary>
    public string? Description { get; set; }

    /// <summary>The last day the goal can be completed on time.</summary>
    public DateOnly ExpiryDate { get; set; }

    /// <summary>Whether the goal is active or completed.</summary>
    public GoalStatus Status { get; set; } = GoalStatus.Active;

    /// <summary>Position in the New / In Progress column (0 = top).</summary>
    public int SortOrder { get; set; }

    /// <summary>When the goal was created, in UTC.</summary>
    public DateTime CreatedAtUtc { get; set; }

    /// <summary>When the goal was completed, in UTC; null while active.</summary>
    public DateTime? CompletedAtUtc { get; set; }

    /// <summary>
    /// Days from <paramref name="today"/> until the expiry date (negative once it has passed).
    /// </summary>
    /// <param name="today">The user's local date.</param>
    /// <returns>The number of whole days left.</returns>
    public int DaysLeft(DateOnly today) => ExpiryDate.DayNumber - today.DayNumber;

    /// <summary>
    /// True when the goal is still active but its expiry date is before <paramref name="today"/>.
    /// </summary>
    /// <param name="today">The user's local date.</param>
    /// <returns>Whether the goal is overdue.</returns>
    public bool IsOverdue(DateOnly today) => Status == GoalStatus.Active && DaysLeft(today) < 0;

    /// <summary>
    /// Returns a copy, so callers cannot change stored data by accident.
    /// </summary>
    /// <returns>A shallow copy of this goal.</returns>
    public Goal Clone() => (Goal)MemberwiseClone();
}
