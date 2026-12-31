using UserPortal.Web.Models;

namespace UserPortal.Web.Services;

/// <summary>
/// Goal rules for the signed-in User account. Every method acts on the current user's goals only;
/// none takes an owner id.
/// </summary>
public interface IGoalService
{
    /// <summary>
    /// Gets the current user's goals split into the three board columns.
    /// </summary>
    /// <returns>The board; empty when the user is not a signed-in User account.</returns>
    Task<GoalBoard> GetBoardAsync();

    /// <summary>
    /// Creates a goal at the top of New / In Progress.
    /// </summary>
    /// <param name="input">The form values.</param>
    /// <returns>Success, or the first validation or access message.</returns>
    Task<OperationResult> CreateAsync(GoalInput input);

    /// <summary>
    /// Changes the name, description and expiry date of a goal in New / In Progress.
    /// </summary>
    /// <param name="goalId">The goal to edit.</param>
    /// <param name="input">The new values.</param>
    /// <returns>Success, or the reason it failed.</returns>
    Task<OperationResult> UpdateAsync(Guid goalId, GoalInput input);

    /// <summary>
    /// Marks an active goal (overdue or not) as completed. It can be reopened later with
    /// <see cref="ReopenAsync"/>.
    /// </summary>
    /// <param name="goalId">The goal to complete.</param>
    /// <returns>Success, or the reason it failed.</returns>
    Task<OperationResult> CompleteAsync(Guid goalId);

    /// <summary>
    /// Makes a completed goal active again and puts it at the top of New / In Progress (or in
    /// Overdue if its expiry date has passed). Only the status changes; name, description and
    /// expiry date are kept.
    /// </summary>
    /// <param name="goalId">The completed goal to reopen.</param>
    /// <returns>Success, or the reason it failed.</returns>
    Task<OperationResult> ReopenAsync(Guid goalId);

    /// <summary>
    /// Deletes a goal permanently.
    /// </summary>
    /// <param name="goalId">The goal to delete.</param>
    /// <returns>Success, or the reason it failed.</returns>
    Task<OperationResult> DeleteAsync(Guid goalId);

    /// <summary>
    /// Moves a goal to a new position in New / In Progress.
    /// </summary>
    /// <param name="goalId">The goal to move.</param>
    /// <param name="targetIndex">The new position (clamped to the column).</param>
    /// <returns>Success, or the reason it failed.</returns>
    Task<OperationResult> MoveAsync(Guid goalId, int targetIndex);
}
