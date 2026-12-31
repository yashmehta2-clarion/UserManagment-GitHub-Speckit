# Bug Assessment: Completed goals cannot be moved back, edited or reopened

- **Slug**: completed-goal-undo
- **Created**: 2026-12-31
- **Source**: pasted text
- **Verdict**: invalid (works as specified; this is a change request, not a defect)
- **Severity**: low

## Report (verbatim or summarized)

> After moving goal from inprogress or new I am not able to undo these changes by dragging back
> to inprogress section or also not found any undo button or edit button to change the state of
> completed goal.

## Symptom

After a goal is moved from **New / In Progress** to **Completed** (by drag or **Mark complete**),
the user cannot get it back to New / In Progress: completed cards cannot be dragged, and once the
short Undo offer is gone there is no Undo, Edit or Reopen button on a completed card (only
**Delete**). The user expects to be able to revert a completed goal at any time.

## Reproduction

1. Sign in as a User account and open **My Goals** (`/goals`).
2. Add a goal, then drag it to **Completed** (or click **Mark complete**).
3. Wait more than 10 seconds, or do any other board action (or reload the page).
4. Try to drag the completed card back to **New / In Progress**: it is not draggable.
5. Look for Undo / Edit / Reopen on the completed card: only **Delete** is shown.

Note: within the first 10 seconds after completing, an **Undo** button *is* shown in the green
success alert at the top of the page (not on the card). [NEEDS CLARIFICATION: did the user see
this alert-level Undo and find it insufficient, or miss it because it isn't on the card?]

## Suspected Code Paths

The behaviour is deliberate and consistent across spec, service and UI:

- `specs/001-user-goals-board/spec.md:264-268` (FR-016, FR-017) — completed goals MUST NOT be
  draggable and "cannot be moved back to New / In Progress, except through Undo".
- `specs/001-user-goals-board/spec.md:269-272` (FR-017a) — Undo is offered only in the success
  alert, for 10 seconds or until the next board action.
- `specs/001-user-goals-board/spec.md:333-335` — "Out of scope: editing completed or overdue
  goals, reopening completed goals (other than the short Undo after completing)".
- `src/UserPortal.Web/Services/GoalService.cs:13` — `UndoWindow = 10 s`.
- `src/UserPortal.Web/Services/GoalService.cs:157-185` — `UndoCompleteAsync` only works for the
  in-memory `PendingCompletion` (latest completion, within the window); every other change clears it
  (`:93`, `:124`, `:198`, `:220`). There is no general "reopen" operation.
- `src/UserPortal.Web/Services/GoalService.cs:110-113` — `UpdateAsync` refuses non-active goals
  ("This goal can no longer be edited.").
- `src/UserPortal.Web/Services/GoalService.cs:210-213` — `MoveAsync` refuses non-active goals.
- `src/UserPortal.Web/Pages/Goals.razor:37-40` — the only Undo button lives in the message alert.
- `src/UserPortal.Web/Pages/Goals.razor:363` — `draggable` is true only for In Progress cards.
- `src/UserPortal.Web/Pages/Goals.razor:387-406` — Edit / Move buttons only for In Progress;
  completed cards get only Delete.
- `src/UserPortal.Web/Pages/Goals.razor:119-129, 678-683` — the In Progress column only accepts
  drops of goals found in `board.InProgress` (`TakeDraggedGoal`), so a completed card could not be
  dropped there even if it were draggable.
- `src/UserPortal.Web/Pages/Goals.razor:610-623` — the Undo button is hidden after 10 s.

## Root Cause Hypothesis

Not a code defect. Feature 001's spec explicitly made completion final apart from a 10-second,
alert-level Undo, and listed reopening/editing completed goals as out of scope; the implementation
matches that exactly. The user's expectation (completion is reversible at any time, by drag or a
button on the card) differs from the agreed requirements. A secondary UX factor is likely: the
Undo appears in the top alert rather than on the card and disappears quickly, so it is easy to
miss. Confidence: **high**.

## Proposed Remediation

Because the spec forbids this behaviour, the fix is a **requirements change first**, then code.
Do not patch the code alone, or code and spec will disagree.

**Preferred**: Add a permanent **Reopen** action for completed goals.

1. Spec (amend 001 if not yet merged to `master`; otherwise new feature `002-reopen-completed-goals`
   via `/speckit-specify`):
   - Change FR-016/FR-017: completed goals offer a **Reopen** button and can be dragged back to
     New / In Progress.
   - Define where a reopened goal goes (suggest: top of New / In Progress, same as a new goal), that
     `CompletedAtUtc` is cleared, and that a reopened goal whose expiry date has passed goes to
     **Overdue**.
   - Remove "reopening completed goals" from Out of scope. Keep "editing completed goals" out of
     scope (Reopen, then Edit, covers it).
2. Service: add `Task<OperationResult> ReopenAsync(Guid goalId)` to `IGoalService` / `GoalService`.
   Completed → Active, `CompletedAtUtc = null`, insert at index 0 of the visible in-progress list
   and `Renumber` (skip when overdue), clear `pendingCompletion`. Failures: "Goal not found." /
   "This goal is not completed."
3. UI (`Goals.razor`):
   - Show a **Reopen** button on completed cards (keyboard-usable, `aria-label="Reopen '<name>'"`,
     FR-018 parity).
   - Make completed cards draggable, and let `TakeDraggedGoal` / the In Progress drop handlers
     accept a completed goal and call `ReopenAsync` (optionally then `MoveAsync` to the drop index).
   - Success alert: "'<name>' was reopened."

**Alternatives**:
- *Longer / more visible Undo only*: put the Undo on the completed card and/or extend the window.
  Smallest change, but still doesn't allow reverting later, which is what the user asked for.
- *Drag-back only, no button*: fails the keyboard parity rule (FR-018, SC-005), so not
  recommended.

**Files likely to change**:
- `specs/001-user-goals-board/spec.md` (or a new `specs/002-.../spec.md`), plus `plan.md`,
  `contracts/goal-service.md`, `contracts/goals-page-ui.md`, `tasks.md`
- `src/UserPortal.Web/Services/IGoalService.cs`
- `src/UserPortal.Web/Services/GoalService.cs`
- `src/UserPortal.Web/Pages/Goals.razor`
- `README.md` (features table, per constitution)

**Tests to add or update**:
- Constitution v2.0.0 Principle IV treats this as a **User Types feature**, so automated tests are
  not required. If tests are added anyway (recommended for the service rule), they would be:
  - `ReopenAsync` on a completed goal makes it Active, clears `CompletedAtUtc`, and puts it at
    the top of New / In Progress.
  - `ReopenAsync` on a completed goal whose expiry has passed puts it in Overdue.
  - `ReopenAsync` on an active or unknown goal fails with the right message.
  - Another user's goal cannot be reopened.
- Manual: reopen by button and by drag, check keyboard-only, reload persistence, dark mode.

## Risks & Considerations

- **Spec/code drift**: changing code without updating FR-016/FR-017 and Out of scope would make
  `/speckit-analyze` and future work disagree with the implementation.
- **Overdue edge case**: reopening an expired goal sends it straight to Overdue, which may confuse
  users. The spec must state this.
- **Storage**: no new key or JSON shape change is needed (`Status` and `CompletedAtUtc` already
  exist), so existing saved goals keep loading (constitution Principle I).
- **Drag handling**: the board's drag code assumes only In Progress cards move. Allowing completed
  cards needs care so that dropping one on the Completed column or on Delete still behaves correctly.
- **Undo interplay**: decide whether the existing 10-second Undo stays (suggest: keep it, since it
  also restores the previous position).

## Open Questions

All resolved by the user on 2026-12-31:

- 001 is **not merged** to `master`, so the 001 spec is amended in place (no new feature branch).
- A reopened goal goes to the **top** of New / In Progress (Overdue if expired).
- Completed goals: **only the state can change** (Reopen). Name, description and expiry date
  cannot be edited while completed.
- The 10-second Undo in the success alert is **removed**; Reopen replaces it.

## Spec Updates (done before the fix)

The requirements now allow this behaviour, so the fix no longer contradicts the spec:

- `specs/001-user-goals-board/spec.md`: new clarification; US3 scenarios 2, 2a and 6; edge case
  "Reopen an expired goal"; FR-016, FR-017, FR-017a, FR-018, FR-020; SC-005, SC-006; Out of scope.
- `specs/001-user-goals-board/contracts/goal-service.md`: `UndoCompleteAsync` → `ReopenAsync`;
  `PendingCompletion` / `UndoWindow` removed.
- `specs/001-user-goals-board/contracts/goals-page-ui.md`: alert text, card buttons, keyboard
  focus, drag-and-drop table.
- `specs/001-user-goals-board/data-model.md`: state transitions; `PendingCompletion` removed.
- `specs/001-user-goals-board/quickstart.md`: scenarios 8, 10–10c.

Verdict after the spec change: **valid change request**. Implement it with `/speckit-bug-fix`.
