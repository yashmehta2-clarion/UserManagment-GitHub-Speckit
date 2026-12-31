# Bug Fix: Completed goals cannot be moved back, edited or reopened

- **Slug**: completed-goal-undo
- **Fixed**: 2026-12-31
- **Assessment**: ./assessment.md
- **Status**: applied

## Summary

Completed goals can now be **reopened at any time**, with a **Reopen** button on the card or by
dragging the card back onto New / In Progress. A reopened goal goes to the top of New / In
Progress (or to Overdue if its expiry date has passed). Only its status changes. The 10-second
Undo in the success alert was removed, as the user asked. The spec was amended first
(see assessment › Spec Updates), so code and spec agree.

## Changes

| File | Change | Notes |
|------|--------|-------|
| `src/UserPortal.Web/Services/IGoalService.cs` | modified | `UndoCompleteAsync` → `ReopenAsync`; doc comments updated |
| `src/UserPortal.Web/Services/GoalService.cs` | modified | Added `ReopenAsync` and `NotCompletedMessage`; removed `UndoWindow`, `PendingCompletion`, `CannotRestoreMessage` and all undo bookkeeping |
| `src/UserPortal.Web/Pages/Goals.razor` | modified | Reopen button on completed cards; completed cards draggable onto New / In Progress only; Undo button, timer, focus and `IDisposable` removed; hint text under Completed |
| `src/UserPortal.Web/wwwroot/css/app.css` | modified | Removed unused `.btn-undo` rules |
| `README.md` | modified | My Goals row describes Reopen instead of Undo |
| `specs/001-user-goals-board/tasks.md` | modified | Added Phase 10 (T050–T053) for this fix |
| `tests/UserPortal.Tests/Services/GoalServiceReopenTests.cs` | added test | 7 service tests for `ReopenAsync` |

Spec files (`spec.md`, `contracts/*.md`, `data-model.md`, `quickstart.md`) were updated before
this command ran. They are listed in assessment.md › Spec Updates.

## Diff Highlights

```csharp
// GoalService.ReopenAsync: status only, top of New / In Progress unless expired
goal.Status = GoalStatus.Active;
goal.CompletedAtUtc = null;
if (!goal.IsOverdue(change.Today))
{
    List<Goal> inProgress = VisibleInProgress(change.Goals.Where(g => g.Id != goalId), change.Today);
    inProgress.Insert(0, goal);
    Renumber(inProgress);
}
```

```razor
@* Goals.razor: completed cards get Reopen instead of Mark complete *@
@if (column == Column.Completed)
{
    <button ... data-test="reopen" aria-label="Reopen '{name}'" @onclick="() => ReopenAsync(goal)">Reopen</button>
}
```

Drag handling: `OnDragStart` records whether the dragged goal is completed
(`IsDraggingCompleted`). While a completed card is dragged:
- only the New / In Progress column is a drop target, and its section, list and cards all call
  `ReopenAsync`;
- the Completed column and the Delete area are not shown as targets;
- no "drop before" marker is shown, because a reopened goal always goes to the top.

## Tests Added or Updated

All in `tests/UserPortal.Tests/Services/GoalServiceReopenTests.cs`:

- `ReopenAsync_CompletedGoal_GoesToTopWithDetailsUnchanged`: it goes to the top, becomes Active with a null `CompletedAtUtc`, and keeps its description and expiry.
- `ReopenAsync_WorksAfterOtherActions`: reopening still works after another change. This is the original complaint.
- `ReopenAsync_ExpiredGoal_GoesToOverdue`
- `ReopenAsync_ActiveGoal_Fails`: returns "This goal is not completed."
- `ReopenAsync_UnknownGoal_Fails`
- `ReopenAsync_AnotherUsersGoal_IsNotFound`
- `ReopenAsync_WhenNotSignedInAsUser_IsDenied`

## Local Verification

- `dotnet test UserPortal.slnx`: passed (158 tests, 0 failed, 0 skipped; includes the 7 new tests).
- `dotnet build UserPortal.slnx --no-incremental`: 0 warnings, 0 errors.
- Manual checks: **not done yet**. Run quickstart scenarios 8 and 10–10c in the browser,
  including dark mode and keyboard-only use. That belongs to `/speckit-bug-test`.

## Deviations from Assessment

- The assessment's header still says **Verdict: invalid**, because it was written before the
  requirements changed. The user then approved the spec change, and the assessment's
  "Spec Updates" section records it as a valid change request. This fix follows that.
- The assessment suggested *keeping* the 10-second Undo. Per the user's answer, it was
  **removed** instead, along with its service state, UI, focus handling and CSS.
- Dropping a completed goal anywhere in New / In Progress puts it at the top, not at the drop
  position. This follows the user's answer ("reopen goals shows on top").
- Added a short hint under the Completed column so users can find Reopen. This was not in the
  assessment.

## Follow-ups

- Run `/speckit-bug-test slug=completed-goal-undo` and the manual quickstart checks.
- `plan.md` and `research.md` (R10) still describe the old Undo design as history. Update them
  if you want every 001 document to match, or run `/speckit-analyze` to list the gaps.
- The whole Goals feature (`src/…/Goal*`, `Goals.razor`, `specs/`) is still **uncommitted** on
  `001-user-goals-board`. Commit it before merging to `master`.
