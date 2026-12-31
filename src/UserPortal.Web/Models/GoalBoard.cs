namespace UserPortal.Web.Models;

/// <summary>
/// The signed-in user's goals split into the three board columns.
/// </summary>
/// <param name="InProgress">Active goals that are not overdue, in the user's order.</param>
/// <param name="Completed">Completed goals, most recently completed first.</param>
/// <param name="Overdue">Active goals past their expiry date, most overdue first.</param>
/// <param name="Today">The local date used to build the board.</param>
/// <param name="LoadError">A message when saved goals could not be read, otherwise null.</param>
public sealed record GoalBoard(
    IReadOnlyList<Goal> InProgress,
    IReadOnlyList<Goal> Completed,
    IReadOnlyList<Goal> Overdue,
    DateOnly Today,
    string? LoadError = null)
{
    /// <summary>
    /// Creates a board with no goals.
    /// </summary>
    /// <param name="today">The local date.</param>
    /// <param name="loadError">An optional error message to show.</param>
    /// <returns>An empty board.</returns>
    public static GoalBoard Empty(DateOnly today, string? loadError = null) => new([], [], [], today, loadError);
}
