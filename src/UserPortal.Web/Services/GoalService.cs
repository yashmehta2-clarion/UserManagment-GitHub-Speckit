using Microsoft.JSInterop;
using UserPortal.Web.Models;

namespace UserPortal.Web.Services;

/// <summary>
/// Goal rules for the signed-in User account: building the board, create, edit, complete,
/// reopen, delete and reorder. All changes are saved through <see cref="IGoalRepository"/>.
/// </summary>
public sealed class GoalService(IGoalRepository repository, IAuthService auth, TimeProvider timeProvider) : IGoalService
{
    internal const string AccessDeniedMessage = "My Goals is only available to signed-in User accounts.";
    internal const string NotFoundMessage = "Goal not found.";
    internal const string UnreadableMessage = "Your saved goals couldn't be read, so the board is empty.";
    internal const string CannotEditMessage = "This goal can no longer be edited.";
    internal const string AlreadyCompletedMessage = "This goal is already completed.";
    internal const string NotCompletedMessage = "This goal is not completed.";
    internal const string CannotReorderMessage = "Only goals in New / In Progress can be reordered.";
    internal const string StorageLoadFailedMessage = "Your goals couldn't be loaded from this browser. Check that site storage is allowed, then reload the page.";
    internal const string StorageSaveFailedMessage = "Your goals couldn't be saved in this browser. Check that site storage is allowed and not full, then try again.";

    /// <inheritdoc />
    public async Task<GoalBoard> GetBoardAsync()
    {
        DateOnly today = Today();
        if (!TryGetOwner(out Guid ownerId))
        {
            return GoalBoard.Empty(today);
        }

        GoalLoadResult loaded;
        try
        {
            loaded = await repository.GetForUserAsync(ownerId);
        }
        catch (JSException)
        {
            // Browser storage is blocked or unavailable: show a message instead of failing the page.
            return GoalBoard.Empty(today, StorageLoadFailedMessage);
        }

        if (loaded.WasUnreadable)
        {
            return GoalBoard.Empty(today, UnreadableMessage);
        }

        List<Goal> goals = OwnedBy(loaded.Goals, ownerId);

        return new GoalBoard(
            InProgress: [.. VisibleInProgress(goals, today).Select(g => g.Clone())],
            Completed: [.. goals.Where(g => g.Status == GoalStatus.Completed)
                .OrderByDescending(g => g.CompletedAtUtc)
                .Select(g => g.Clone())],
            Overdue: [.. goals.Where(g => g.IsOverdue(today))
                .OrderBy(g => g.ExpiryDate)
                .ThenBy(g => g.SortOrder)
                .Select(g => g.Clone())],
            Today: today);
    }

    /// <inheritdoc />
    public Task<OperationResult> CreateAsync(GoalInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        return ChangeAsync(change =>
        {
            if (FirstError(input, change.Today) is { } error)
            {
                return OperationResult.Failure(error);
            }

            Goal goal = new()
            {
                OwnerId = change.OwnerId,
                Name = input.Name.Trim(),
                Description = NormalizeDescription(input.Description),
                ExpiryDate = input.ExpiryDate.GetValueOrDefault(),
                Status = GoalStatus.Active,
                CreatedAtUtc = timeProvider.GetUtcNow().UtcDateTime
            };

            List<Goal> inProgress = VisibleInProgress(change.Goals, change.Today);
            inProgress.Insert(0, goal);
            Renumber(inProgress);
            change.Goals.Add(goal);

            return OperationResult.Success();
        });
    }

    /// <inheritdoc />
    public Task<OperationResult> UpdateAsync(Guid goalId, GoalInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        return ChangeAsync(change =>
        {
            if (Find(change.Goals, goalId) is not { } goal)
            {
                return OperationResult.Failure(NotFoundMessage);
            }

            if (goal.Status != GoalStatus.Active || goal.IsOverdue(change.Today))
            {
                return OperationResult.Failure(CannotEditMessage);
            }

            if (FirstError(input, change.Today) is { } error)
            {
                return OperationResult.Failure(error);
            }

            goal.Name = input.Name.Trim();
            goal.Description = NormalizeDescription(input.Description);
            goal.ExpiryDate = input.ExpiryDate.GetValueOrDefault();

            return OperationResult.Success();
        });
    }

    /// <inheritdoc />
    public Task<OperationResult> CompleteAsync(Guid goalId) => ChangeAsync(change =>
    {
        if (Find(change.Goals, goalId) is not { } goal)
        {
            return OperationResult.Failure(NotFoundMessage);
        }

        if (goal.Status == GoalStatus.Completed)
        {
            return OperationResult.Failure(AlreadyCompletedMessage);
        }

        List<Goal> inProgress = VisibleInProgress(change.Goals, change.Today);

        goal.Status = GoalStatus.Completed;
        goal.CompletedAtUtc = timeProvider.GetUtcNow().UtcDateTime;

        inProgress.Remove(goal);
        Renumber(inProgress);

        return OperationResult.Success();
    });

    /// <inheritdoc />
    public Task<OperationResult> ReopenAsync(Guid goalId) => ChangeAsync(change =>
    {
        if (Find(change.Goals, goalId) is not { } goal)
        {
            return OperationResult.Failure(NotFoundMessage);
        }

        if (goal.Status != GoalStatus.Completed)
        {
            return OperationResult.Failure(NotCompletedMessage);
        }

        // Only the status changes; name, description and expiry date are kept.
        goal.Status = GoalStatus.Active;
        goal.CompletedAtUtc = null;

        if (!goal.IsOverdue(change.Today))
        {
            List<Goal> inProgress = VisibleInProgress(change.Goals.Where(g => g.Id != goalId), change.Today);
            inProgress.Insert(0, goal);
            Renumber(inProgress);
        }

        return OperationResult.Success();
    });

    /// <inheritdoc />
    public Task<OperationResult> DeleteAsync(Guid goalId) => ChangeAsync(change =>
    {
        if (Find(change.Goals, goalId) is not { } goal)
        {
            return OperationResult.Failure(NotFoundMessage);
        }

        change.Goals.Remove(goal);
        Renumber(VisibleInProgress(change.Goals, change.Today));

        return OperationResult.Success();
    });

    /// <inheritdoc />
    public Task<OperationResult> MoveAsync(Guid goalId, int targetIndex) => ChangeAsync(change =>
    {
        if (Find(change.Goals, goalId) is not { } goal)
        {
            return OperationResult.Failure(NotFoundMessage);
        }

        if (goal.Status != GoalStatus.Active || goal.IsOverdue(change.Today))
        {
            return OperationResult.Failure(CannotReorderMessage);
        }

        List<Goal> inProgress = VisibleInProgress(change.Goals, change.Today);
        inProgress.Remove(goal);
        inProgress.Insert(Math.Clamp(targetIndex, 0, inProgress.Count), goal);
        Renumber(inProgress);

        return OperationResult.Success();
    });

    private async Task<OperationResult> ChangeAsync(Func<GoalChange, OperationResult> apply)
    {
        if (!TryGetOwner(out Guid ownerId))
        {
            return OperationResult.Failure(AccessDeniedMessage);
        }

        try
        {
            GoalLoadResult loaded = await repository.GetForUserAsync(ownerId);
            List<Goal> goals = OwnedBy(loaded.Goals, ownerId);

            OperationResult result = apply(new GoalChange(ownerId, goals, Today()));
            if (result.Succeeded)
            {
                await repository.SaveForUserAsync(ownerId, goals);
            }

            return result;
        }
        catch (JSException)
        {
            // Browser storage is blocked or full: nothing was saved.
            return OperationResult.Failure(StorageSaveFailedMessage);
        }
    }

    private bool TryGetOwner(out Guid ownerId)
    {
        if (auth.CurrentUser is { Role: UserRole.User } user)
        {
            ownerId = user.Id;
            return true;
        }

        ownerId = Guid.Empty;
        return false;
    }

    private DateOnly Today() => DateOnly.FromDateTime(timeProvider.GetLocalNow().DateTime);

    private static List<Goal> OwnedBy(IEnumerable<Goal> goals, Guid ownerId) =>
        [.. goals.Where(g => g.OwnerId == ownerId)];

    private static List<Goal> VisibleInProgress(IEnumerable<Goal> goals, DateOnly today) =>
        [.. goals.Where(g => g.Status == GoalStatus.Active && !g.IsOverdue(today)).OrderBy(g => g.SortOrder)];

    private static void Renumber(List<Goal> ordered)
    {
        for (int i = 0; i < ordered.Count; i++)
        {
            ordered[i].SortOrder = i;
        }
    }

    private static Goal? Find(List<Goal> goals, Guid goalId) => goals.Find(g => g.Id == goalId);

    private static string? FirstError(GoalInput input, DateOnly today) =>
        GoalValidator.Validate(input, today).FirstOrDefault()?.Message;

    private static string? NormalizeDescription(string? description) =>
        string.IsNullOrWhiteSpace(description) ? null : description.Trim();

    /// <summary>The goal list being changed, with its owner and today's date.</summary>
    private sealed record GoalChange(Guid OwnerId, List<Goal> Goals, DateOnly Today);
}
