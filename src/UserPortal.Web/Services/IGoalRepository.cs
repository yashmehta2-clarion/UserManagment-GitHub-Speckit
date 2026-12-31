using UserPortal.Web.Models;

namespace UserPortal.Web.Services;

/// <summary>
/// Loads and saves one user's goals.
/// </summary>
public interface IGoalRepository
{
    /// <summary>
    /// Loads all goals owned by a user.
    /// </summary>
    /// <param name="ownerId">The owner's user id.</param>
    /// <returns>The goals, and whether the saved data could not be read.</returns>
    Task<GoalLoadResult> GetForUserAsync(Guid ownerId);

    /// <summary>
    /// Replaces all saved goals for a user.
    /// </summary>
    /// <param name="ownerId">The owner's user id.</param>
    /// <param name="goals">The full list of the user's goals.</param>
    Task SaveForUserAsync(Guid ownerId, IEnumerable<Goal> goals);
}

/// <summary>
/// The result of loading a user's goals.
/// </summary>
/// <param name="Goals">The goals that were loaded (empty when none or unreadable).</param>
/// <param name="WasUnreadable">True when saved data existed but could not be read.</param>
public sealed record GoalLoadResult(IReadOnlyList<Goal> Goals, bool WasUnreadable);
