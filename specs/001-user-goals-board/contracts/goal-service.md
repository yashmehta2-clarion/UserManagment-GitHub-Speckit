# Contract: Goal services

Internal C# interfaces that the goals page depends on. All are registered as singletons in
`ServiceCollectionExtensions.AddUserPortalServices`. Field rules are in
[data-model.md](../data-model.md).

## IGoalService (`Services/IGoalService.cs`)

Acts on the **currently signed-in** user only (from `IAuthService.CurrentUser`). No method takes
an owner id.

```csharp
public interface IGoalService
{
    Task<GoalBoard> GetBoardAsync();
    Task<OperationResult> CreateAsync(GoalInput input);
    Task<OperationResult> UpdateAsync(Guid goalId, GoalInput input);
    Task<OperationResult> CompleteAsync(Guid goalId);
    Task<OperationResult> ReopenAsync(Guid goalId);
    Task<OperationResult> DeleteAsync(Guid goalId);
    Task<OperationResult> MoveAsync(Guid goalId, int targetIndex);
}
```

| Method | Succeeds when | Effect | Failure messages (examples) |
|--------|---------------|--------|-----------------------------|
| `GetBoardAsync` | Signed-in User account | Returns a `GoalBoard` (copies). Not signed in or not a User: an empty board with `LoadError = null` (the page shows its own access card). `LoadError` is set in two cases: saved data can't be read ("Your saved goals couldn't be read, so the board is empty."), or browser storage is blocked or unavailable ("Your goals couldn't be loaded from this browser. Check that site storage is allowed, then reload the page."). Either way the board is empty. | — |
| `CreateAsync` | Input passes `GoalValidator` | New Active goal at position 0; others shift down | First validation message; access message |
| `UpdateAsync` | Goal is own, Active, not overdue; input valid | Name, description and expiry updated; position kept | "This goal can no longer be edited." / "Goal not found." |
| `CompleteAsync` | Goal is own and Active (overdue or not) | `Status = Completed`, `CompletedAtUtc = now`; remaining New / In Progress goals renumbered | "This goal is already completed." / "Goal not found." |
| `ReopenAsync` | Goal is own and Completed (at any time) | `Status = Active`, `CompletedAtUtc = null`; inserted at position 0 of New / In Progress and renumbered (or shown in Overdue if its expiry date has passed). Name, description and expiry date are not changed | "This goal is not completed." / "Goal not found." |
| `DeleteAsync` | Goal is own | Removed permanently; remaining order renumbered | "Goal not found." |
| `MoveAsync` | Goal is own, Active, not overdue; `targetIndex` clamped to `0..count-1` | Goal moved to that index in New / In Progress; renumbered 0..n-1 | "Only goals in New / In Progress can be reordered." |

Shared rules:

- Access message for every method when the user isn't a signed-in User account:
  "My Goals is only available to signed-in User accounts."
- "Today" comes from the injected `TimeProvider` (local date); timestamps are UTC.
- User-facing failures return `OperationResult.Failure`; only programming errors throw
  (`ArgumentNullException` for a null `input`).
- Every successful change saves the user's full goal list in one write.
- If browser storage fails while loading or saving a change (`JSException`), every change method
  returns "Your goals couldn't be saved in this browser. Check that site storage is allowed and
  not full, then try again." Nothing is saved.
- There is no time-limited Undo (removed 2026-12-31, bug `completed-goal-undo`); `ReopenAsync`
  replaces it. The service keeps no in-memory undo state.

## GoalValidator (`Services/GoalValidator.cs`)

```csharp
public static class GoalValidator
{
    public const int MaxNameLength = 100;
    public const int MaxDescriptionLength = 500;
    public static IReadOnlyList<GoalFieldError> Validate(GoalInput input, DateOnly today);
}

public sealed record GoalFieldError(string Field, string Message); // Field = nameof(GoalInput.X)
```

| Field | Message |
|-------|---------|
| `Name` (empty/whitespace) | "Enter a goal name." |
| `Name` (too long) | "Goal name must be 100 characters or fewer." |
| `Description` (too long) | "Description must be 500 characters or fewer." |
| `ExpiryDate` (missing) | "Choose an expiry date." |
| `ExpiryDate` (past) | "Expiry date can't be in the past." |

## IGoalRepository (`Services/IGoalRepository.cs`)

```csharp
public interface IGoalRepository
{
    Task<GoalLoadResult> GetForUserAsync(Guid ownerId);
    Task SaveForUserAsync(Guid ownerId, IEnumerable<Goal> goals);
}

public sealed record GoalLoadResult(IReadOnlyList<Goal> Goals, bool WasUnreadable);
```

Implemented by `LocalStorageGoalRepository` over `IBrowserStorage`, using the key
`userportal.goals.{ownerId}`. Missing key → empty list. Unreadable JSON → empty list with
`WasUnreadable = true`.

## GoalDisplay (`Services/GoalDisplay.cs`)

Static helpers, like `UserDisplay`: `Urgency(Goal, DateOnly today)`, `DueLabel(Goal, DateOnly today)`,
`UrgencyCss(GoalUrgency)`, `BadgeCss(GoalUrgency)` (the colour of the due label) and
`FormatDate` (overloads for `DateOnly` and `DateTime`, the second for "Completed {date}").
`DueSoonDays = 2` is the single source of the due soon window.
