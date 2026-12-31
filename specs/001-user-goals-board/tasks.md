---

description: "Task list for the Personal Goals Board feature"
---

# Tasks: Personal Goals Board

**Input**: [Design documents](./) (plan.md, spec.md, research.md, data-model.md, contracts/, quickstart.md)

**Prerequisites**: plan.md (required), spec.md (required for user stories), research.md, data-model.md, contracts/

**Tests**: None. This is a User Types feature (constitution Principle IV), so no unit,
integration, end-to-end or coverage tasks are included. Verification is the manual
[quickstart.md](./quickstart.md) run in the Polish phase. Do not modify or delete anything in
`tests/UserPortal.Tests`.

**Organization**: Tasks are grouped by user story so each story can be built and checked as its
own increment.

**Revision**: Regenerated 2026-12-31 to add Undo after completing (spec FR-017a, research R10)
and the `/speckit-analyze` fixes: no drags while saving (U2, R11), `LoadError` only for
unreadable data (I1), and the corrected T019 dependency (I4).

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel (different files, no dependencies on incomplete tasks)
- **[Story]**: Which user story this task belongs to (US1–US4)
- All paths are relative to the repository root; the app lives in `src/UserPortal.Web/`

## Conventions for every task

- Follow constitution Principles II, V and VI:
  - file-scoped namespaces, `sealed` types, primary constructors for DI;
  - XML `<summary>` on public types and members;
  - `OperationResult` for user-facing failures and `TimeProvider` for dates and times;
  - no new NuGet packages and no new build warnings.
- Field rules live in [data-model.md](./data-model.md). Tasks cite them as
  `data-model.md › Entity.field` instead of repeating them.
- Service behaviour and messages live in [contracts/goal-service.md](./contracts/goal-service.md);
  page layout, `data-test` names and drag rules live in
  [contracts/goals-page-ui.md](./contracts/goals-page-ui.md).

---

## Phase 1: Setup (Shared Infrastructure)

**Purpose**: Confirm the starting point. No new projects or packages are needed.

- [X] T001 Run `dotnet build UserPortal.slnx` on branch `001-user-goals-board` and note the current warning count as the baseline (Definition of Done: no new warnings)

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: Models, storage, a read-only goal service and the board's base styles that every story needs.

**⚠️ CRITICAL**: No user story work can begin until this phase is complete.

- [X] T002 [P] Create `GoalStatus` enum (`Active = 0`, `Completed = 1`) per data-model.md › GoalStatus in src/UserPortal.Web/Models/GoalStatus.cs
- [X] T003 [P] Create sealed `Goal` class with `Clone()` (like `User`) and properties per data-model.md › `Goal.Id`, `Goal.OwnerId`, `Goal.Name`, `Goal.Description`, `Goal.ExpiryDate` (`DateOnly`), `Goal.Status` (default `GoalStatus.Active`), `Goal.SortOrder`, `Goal.CreatedAtUtc`, `Goal.CompletedAtUtc` (`DateTime?`) in src/UserPortal.Web/Models/Goal.cs
- [X] T004 [P] Create sealed `GoalInput` form model with `GoalInput.Name`, `GoalInput.Description`, `GoalInput.ExpiryDate` (`DateOnly?`) per data-model.md › GoalInput, plus static `FromGoal(Goal)`, in src/UserPortal.Web/Models/GoalInput.cs
- [X] T005 [P] Create sealed record `GoalBoard` with `GoalBoard.InProgress`, `GoalBoard.Completed`, `GoalBoard.Overdue`, `GoalBoard.Today`, `GoalBoard.LoadError` per data-model.md › GoalBoard, plus a static `Empty(DateOnly today, string? loadError = null)` factory, in src/UserPortal.Web/Models/GoalBoard.cs
- [X] T006 Create source-generated `GoalJsonContext` (`[JsonSourceGenerationOptions(UseStringEnumConverter = true)]`, `[JsonSerializable(typeof(List<Goal>))]`), following `UserJsonContext`, in src/UserPortal.Web/Services/GoalJsonContext.cs (depends on T002, T003)
- [X] T007 [P] Create `IGoalRepository` and the `GoalLoadResult(IReadOnlyList<Goal> Goals, bool WasUnreadable)` record per contracts/goal-service.md › IGoalRepository in src/UserPortal.Web/Services/IGoalRepository.cs (depends on T003)
- [X] T008 Implement `LocalStorageGoalRepository(IBrowserStorage storage)` in src/UserPortal.Web/Services/LocalStorageGoalRepository.cs (depends on T006, T007), per data-model.md › Storage:
  - add `public const string StorageKeyPrefix = "userportal.goals."`; the key is `StorageKeyPrefix + ownerId.ToString("D")`;
  - a missing key returns an empty list, and a `JsonException` returns an empty list with `WasUnreadable = true`;
  - save with `GoalJsonContext.Default.ListGoal`.
- [X] T009 Create `IGoalService` with only `Task<GoalBoard> GetBoardAsync()` for now (later stories add their methods) in src/UserPortal.Web/Services/IGoalService.cs (depends on T005)
- [X] T010 Implement `GoalService(IGoalRepository repository, IAuthService auth, TimeProvider timeProvider)` in src/UserPortal.Web/Services/GoalService.cs (depends on T008, T009):
  - **Private helpers:** `Today()` (`DateOnly.FromDateTime(timeProvider.GetLocalNow().DateTime)`), `TryGetOwner(out Guid ownerId)` (signed in and `Role == UserRole.User`), and a `const string AccessDeniedMessage` with the contract's access message.
  - **`GetBoardAsync` columns:** split goals using the data-model.md › Derived values rules.
  - **`GetBoardAsync` ordering:** per data-model.md › `GoalBoard.InProgress` (by `Goal.SortOrder`), `GoalBoard.Completed` (by `Goal.CompletedAtUtc` descending) and `GoalBoard.Overdue` (by `Goal.ExpiryDate` ascending).
  - **Return values:** `Clone()` copies.
  - **Unreadable data:** set `GoalBoard.LoadError` to "Your saved goals couldn't be read, so the board is empty." only when the repository reports `WasUnreadable`.
  - **Access:** for a user who isn't a signed-in User account, return `GoalBoard.Empty(today)` with no `LoadError` (contracts/goal-service.md, analysis I1).
- [X] T011 Register `services.AddSingleton<IGoalRepository, LocalStorageGoalRepository>()` and `services.AddSingleton<IGoalService, GoalService>()` after the existing registrations in src/UserPortal.Web/Services/ServiceCollectionExtensions.cs (depends on T010)
- [X] T012 [P] Add the goals-board base styles to src/UserPortal.Web/wwwroot/css/app.css:
  - board-scoped custom properties on `.goals-board` (light values from research.md R9: board background, the three column backgrounds and borders, card), with dark values inside the existing `@media (prefers-color-scheme: dark)` block;
  - `.goals-board` grid of three columns, `.goal-column` (with `--inprogress`, `--completed` and `--overdue` modifiers), `.goal-column-header` with a count badge, `.goal-card` (white/dark card with a soft shadow, wrapping long text), `.goal-empty`, and `.field-error`;
  - columns stacked at the existing `max-width: 720px` breakpoint.

**Checkpoint**: The app builds; services resolve; nothing is visible to users yet.

---

## Phase 3: User Story 1 - Create a personal goal and see it on the board (Priority: P1) 🎯 MVP

**Goal**: User accounts get a My Goals menu item and a page where they can create and edit
goals and see them in the three pastel columns. Goals are saved per user, and Admins are shut out.

**Independent Test**: Sign in as `user` / `User@123`, open My Goals, create a goal, edit it,
reload, and confirm it is still at the top of New / In Progress. Sign in as `admin` and confirm
there is no menu item and `/goals` shows the access message (quickstart scenarios 1–6, 9, 17, 18).

- [X] T013 [P] [US1] Create static `GoalValidator` in src/UserPortal.Web/Services/GoalValidator.cs. It has:
  - constants `MaxNameLength = 100` and `MaxDescriptionLength = 500`;
  - the `GoalFieldError(string Field, string Message)` record;
  - `Validate(GoalInput input, DateOnly today)`, which checks data-model.md › `GoalInput.Name` (against `Goal.Name`), `GoalInput.Description` (against `Goal.Description`) and `GoalInput.ExpiryDate` (against `Goal.ExpiryDate`), returning one error per field with the messages in contracts/goal-service.md › GoalValidator.
- [X] T014 [P] [US1] Create static `GoalDisplay` with `FormatDate(DateOnly)` (same date style as `UserDisplay.FormatDate`) and `FormatDate(DateTime utc)` for completion dates, in src/UserPortal.Web/Services/GoalDisplay.cs
- [X] T015 [US1] Add `CreateAsync(GoalInput input)` and `UpdateAsync(Guid goalId, GoalInput input)` to src/UserPortal.Web/Services/IGoalService.cs (depends on T009)
- [X] T016 [US1] Implement `CreateAsync` in src/UserPortal.Web/Services/GoalService.cs (depends on T013, T015). It:
  - checks access, validates with `GoalValidator` (returns the first message on failure) and throws `ArgumentNullException` for a null input;
  - builds the goal per data-model.md › `Goal.Id` (new), `Goal.OwnerId` (from `CurrentUser`), `Goal.Name` and `Goal.Description` (trimmed, empty description → `null`), `Goal.ExpiryDate`, `Goal.Status` (`Active`) and `Goal.CreatedAtUtc` (UTC now);
  - inserts it at `Goal.SortOrder` 0, renumbers the other visible New / In Progress goals 0..n-1, and saves.
- [X] T017 [US1] Implement `UpdateAsync` in src/UserPortal.Web/Services/GoalService.cs (depends on T016). It:
  - finds the user's own goal ("Goal not found." otherwise);
  - allows the edit only when the goal is `Active` and not overdue ("This goal can no longer be edited.");
  - validates, then updates data-model.md › `Goal.Name`, `Goal.Description` and `Goal.ExpiryDate`, keeping `Goal.SortOrder` unchanged, and saves.
- [X] T018 [P] [US1] Add the My Goals link to src/UserPortal.Web/Layout/MainLayout.razor: `<NavLink class="nav-link" href="goals" data-test="nav-goals">My Goals</NavLink>`, rendered only when `user.Role == UserRole.User` (contracts/goals-page-ui.md › Route and navigation)
- [X] T019 [US1] Create the `/goals` page shell in src/UserPortal.Web/Pages/Goals.razor (depends on T009, T011). It:
  - has `@page "/goals"`, `<PageTitle>My Goals · User Portal</PageTitle>`, `@inject IGoalService` and `@inject IAuthService`;
  - shows the access-denied card (`goals-access-denied`), styled like `ManageUsers.razor`, when the current user isn't a User account;
  - otherwise shows the page header and hint, loads `GoalBoard` in `OnInitializedAsync`, and shows a dismissible message alert (`goal-message`: `alert-success` with `role="status"` or `alert-error` with `role="alert"`), plus an error alert when `GoalBoard.LoadError` is set.
- [X] T020 [US1] Add the create/edit form to src/UserPortal.Web/Pages/Goals.razor (depends on T016, T019). It has:
  - labelled Name (`maxlength` = `GoalValidator.MaxNameLength`), Description textarea (`maxlength` = `GoalValidator.MaxDescriptionLength`, with a live character counter) and Expiry date (`type="date"`, `min` = today) fields with the contract's `data-test` names;
  - validation on submit through `GoalValidator.Validate`, with each field's message in `<span class="field-error" data-test="error-{field}">` and `aria-invalid`/`aria-describedby` set;
  - a call to `CreateAsync`, then a success alert "'{name}' was added.", a cleared form and a board reload;
  - a `busy` flag that disables the Save button while saving.
- [X] T021 [US1] Render the board in src/UserPortal.Web/Pages/Goals.razor (depends on T014, T020). It shows:
  - the `.goals-board` with three `.goal-column` sections (`col-inprogress`, `col-completed`, `col-overdue`), each with a heading, a count badge (`count-*`) and the contract's empty-state text;
  - `.goal-card` items keyed by `Goal.Id` with `data-test="goal-{id}"`, showing the name, the description (if any), "Expires {date}" and, for completed goals, "Completed {date}".
- [X] T022 [US1] Add editing to src/UserPortal.Web/Pages/Goals.razor (depends on T017, T021). It:
  - adds an **Edit** button (`edit`, aria-label "Edit '{name}'") on New / In Progress cards only, which fills the form with `GoalInput.FromGoal` and switches it to "Save changes" with a Cancel edit button (`goal-cancel-edit`);
  - on save, calls `UpdateAsync` and shows "'{name}' was updated."; Cancel restores the empty create form;
  - moves focus to the Name field when editing starts.

**Checkpoint**: US1 is fully usable on its own. Run quickstart scenarios 1–6, 9, 17 and 18.

---

## Phase 4: User Story 2 - Spot goals that are due soon or overdue (Priority: P1)

**Goal**: Due-soon goals (0–2 days left) get an amber highlight and label; overdue goals move to
Overdue with the strongest warning, and an alert counts them.

**Independent Test**: With goals due today, in 2 days and in 5 days, plus one whose stored
`ExpiryDate` is set to yesterday in DevTools, confirm the highlights, labels, Overdue column and
overdue alert (quickstart scenarios 5 and 13).

- [X] T023 [US2] Add urgency helpers to src/UserPortal.Web/Services/GoalDisplay.cs, using the data-model.md › Derived values rules based on `Goal.ExpiryDate` and `Goal.Status`:
  - the `GoalUrgency` enum (`Normal`, `DueSoon`, `Overdue`) and `Urgency(Goal, DateOnly today)`;
  - `DueLabel(Goal, DateOnly today)`, which returns "Due today", "Due tomorrow", "Due in 2 days", "Overdue by 1 day" or "Overdue by N days", and an empty string for normal or completed goals;
  - `UrgencyCss(GoalUrgency)`, which returns `goal-card--due-soon`, `goal-card--overdue` or an empty string.
- [X] T024 [P] [US2] Add urgency styles from research.md R9 to src/UserPortal.Web/wwwroot/css/app.css, with light and dark values:
  - `.goal-card--due-soon`: amber background, amber left border and label colour;
  - `.goal-card--overdue`: 2px red border plus a `.badge-overdue` solid red badge with white text;
  - `.badge-due-soon`;
  - an `.alert-warning`-style `.overdue-alert` using the overdue accent.
- [X] T025 [US2] Show urgency in src/UserPortal.Web/Pages/Goals.razor (depends on T021, T023):
  - add `GoalDisplay.UrgencyCss` to each card's class list;
  - show a text badge with `GoalDisplay.DueLabel` (so the meaning doesn't rely on colour alone, FR-012);
  - add the overdue summary alert (`overdue-alert`, `role="alert"`) "You have N overdue goal(s)." above the board when `GoalBoard.Overdue.Count > 0`.

**Checkpoint**: US1 and US2 both work. Due-soon and overdue goals are clear at a glance.

---

## Phase 5: User Story 3 - Complete or delete goals by dragging and with buttons (Priority: P2)

**Goal**: New / In Progress goals can be dragged to Completed or to a Delete area. Overdue and
completed goals can't be dragged and use buttons instead. Every delete is confirmed, every
completion can be undone for 10 seconds, and nothing can be dragged while a change is saving.

**Independent Test**: Drag a goal to Completed, Undo it, complete it again and reload; drag one
to the Delete area and cancel, then confirm; try to drag overdue and completed goals; use Mark
complete and Undo on an overdue goal (quickstart scenarios 10–10c, 11, 12, 14, 15, 22, 24).

- [X] T026 [US3] Add `CompleteAsync(Guid goalId)`, `UndoCompleteAsync(Guid goalId)` and `DeleteAsync(Guid goalId)` to src/UserPortal.Web/Services/IGoalService.cs (depends on T015)
- [X] T027 [US3] Implement `CompleteAsync` and `DeleteAsync` in src/UserPortal.Web/Services/GoalService.cs (depends on T026):
  - **Undo state:** add `public static readonly TimeSpan UndoWindow = TimeSpan.FromSeconds(10)`, a private `PendingCompletion` record with data-model.md › `PendingCompletion.OwnerId`, `PendingCompletion.GoalId`, `PendingCompletion.PreviousIndex` and `PendingCompletion.CompletedAt`, and a nullable instance field holding it (not `static`).
  - **Complete:** works on an own `Active` goal, overdue or not. Sets data-model.md › `Goal.Status` to `Completed` and `Goal.CompletedAtUtc` to UTC now. Records the pending completion with the goal's visible New / In Progress index (-1 if it was overdue) and `timeProvider.GetUtcNow()`. A goal that's already completed returns "This goal is already completed.".
  - **Delete:** removes any own goal permanently, renumbers the remaining visible New / In Progress goals' `Goal.SortOrder` 0..n-1, and clears the pending completion.
  - **Clearing the undo:** also clear the pending completion at the end of a successful `CreateAsync` and `UpdateAsync`.
  - **Common rules:** both methods check access, return "Goal not found." for unknown ids, and save once.
- [X] T028 [US3] Implement `UndoCompleteAsync` in src/UserPortal.Web/Services/GoalService.cs (depends on T027), per contracts/goal-service.md and research.md R10:
  - **When it's allowed:** the pending completion's owner and goal match, and the time since data-model.md › `PendingCompletion.CompletedAt` is no more than `UndoWindow`; otherwise return "This goal can no longer be restored.".
  - **What it does:** sets `Goal.Status` back to `Active` and `Goal.CompletedAtUtc` to `null`.
  - **Position:** if the goal isn't overdue, reinserts it at `PendingCompletion.PreviousIndex` (clamped to the visible range) and renumbers `Goal.SortOrder` 0..n-1; an overdue goal simply returns to Overdue.
  - **Finish:** clears the pending completion and saves.
- [X] T029 [US3] Add the buttons and delete confirmation to src/UserPortal.Web/Pages/Goals.razor (depends on T021, T027):
  - per-column buttons per contracts/goals-page-ui.md › Goal card: **Mark complete** (`complete`) on New / In Progress and Overdue cards, **Delete** (`delete`) on all cards; aria-labels name the goal; all disabled while `busy`;
  - a single `pendingDelete` state that shows the confirm bar (`delete-confirm`) "Delete '{name}'? This can't be undone." with **Delete** (`confirm-delete`, `btn-danger`) and **Cancel** (`cancel-delete`), with focus moved to Cancel;
  - success alerts "'{name}' was marked complete." and "'{name}' was deleted.", and error alerts from `OperationResult.Error`;
  - no Edit button on Overdue and Completed cards.
- [X] T030 [US3] Add Undo to src/UserPortal.Web/Pages/Goals.razor (depends on T028, T029):
  - **Showing Undo:** after any successful complete (button or drag), keep `undoGoalId` and show an **Undo** button (`undo-complete`) inside the success alert.
  - **Timer:** start a `Task.Delay(GoalService.UndoWindow, token)` with a `CancellationTokenSource` that hides the button when it ends (`InvokeAsync(StateHasChanged)`). Cancel the timer and hide Undo on any other board action or when the alert is dismissed.
  - **Selecting Undo:** calls `UndoCompleteAsync`, shows "'{name}' was restored." and reloads the board.
  - **Cleanup:** add `@implements IDisposable` and cancel the timer in `Dispose`.
- [X] T031 [US3] Add drag and drop between columns to src/UserPortal.Web/Pages/Goals.razor (depends on T030), per contracts/goals-page-ui.md › Drag and drop:
  - **State and handlers:** `draggingGoalId` and `dragOverZone` fields. Only New / In Progress cards get `draggable="@(!busy)"` with `@ondragstart`/`@ondragend`; Completed and Overdue cards get `draggable="false"`.
  - **Drop targets:** the Completed column and a Delete area (`drop-delete`, "Drop here to delete", shown only while dragging) get `@ondragenter`, `@ondragleave`, `@ondragover:preventDefault` and `@ondrop`. Dropping on Completed goes through the same complete-and-offer-Undo path as the button; dropping on the Delete area opens the confirm bar.
  - **While saving:** every drop handler returns immediately when `busy` (research.md R11).
  - **Invalid targets:** the Overdue column has no `preventDefault`, so nothing can be dropped there.
  - **Firefox:** put the plain attribute `ondragstart="event.dataTransfer.setData('text/plain', '')"` on the board wrapper element (research.md R1).
  - **Reset:** clear the drag state on `dragend`, so the card goes back to where it was after an invalid drop.
- [X] T032 [P] [US3] Add drag styles from research.md R2 and R9 to src/UserPortal.Web/wwwroot/css/app.css:
  - `.goal-card[draggable="true"] { cursor: grab; }`;
  - `.is-dragging` (opacity .45, scale .98), `.is-drop-target` (dashed outline) and `.is-drag-over` (stronger tint), with `transition` on opacity, transform, background-color and outline-color;
  - the `.goal-delete-zone` pastel rose dashed area (light and dark);
  - an `.alert .btn-undo` link-style button that is readable on the success alert;
  - a `@media (prefers-reduced-motion: reduce)` rule that turns the transitions off.

**Checkpoint**: US1–US3 work. Goals can be completed (with Undo) or deleted by drag or keyboard, and invalid or mid-save drags change nothing.

---

## Phase 6: User Story 4 - Reorder goals in New / In Progress (Priority: P3)

**Goal**: Users put New / In Progress goals in their own order by dragging or with Move up /
Move down, and the order is kept after reload.

**Independent Test**: Create three goals, drag the bottom one to the top, use Move down once,
reload, and confirm the order (quickstart scenarios 7 and 8).

- [X] T033 [US4] Add `MoveAsync(Guid goalId, int targetIndex)` to src/UserPortal.Web/Services/IGoalService.cs (depends on T026)
- [X] T034 [US4] Implement `MoveAsync` in src/UserPortal.Web/Services/GoalService.cs (depends on T028, T033):
  - works only on an own goal that is `Active` and not overdue ("Only goals in New / In Progress can be reordered." otherwise);
  - clamps `targetIndex` to the visible New / In Progress range, moves the goal there and renumbers data-model.md › `Goal.SortOrder` 0..n-1 for the visible goals (research.md R7);
  - leaves overdue goals' `SortOrder` untouched, clears the pending completion, then saves.
- [X] T035 [US4] Add **Move up** (`move-up`) and **Move down** (`move-down`) buttons to New / In Progress cards in src/UserPortal.Web/Pages/Goals.razor (depends on T031, T034). They:
  - have aria-labels "Move '{name}' up/down";
  - are disabled on the first and last card respectively, and while `busy`;
  - call `MoveAsync(id, index ∓ 1)`, hide any Undo offer, and keep keyboard focus on the moved card's same button after the reload.
- [X] T036 [US4] Add drag reordering to src/UserPortal.Web/Pages/Goals.razor (depends on T035):
  - each New / In Progress card is a drop target (`@ondragover:preventDefault`, `@ondragenter` sets `dropBeforeGoalId`, `@ondrop` calls `MoveAsync` with that card's index);
  - the column's empty space below the cards drops at the end;
  - drops are ignored while `busy` (research.md R11);
  - the hovered card gets `.drop-before`, and the drop state is cleared on `dragend`.
- [X] T037 [P] [US4] Add the `.goal-card.drop-before` reorder marker (a 3px top border in the New / In Progress accent, with a transition) for light and dark mode to src/UserPortal.Web/wwwroot/css/app.css

**Checkpoint**: All four stories work together.

---

## Phase 7: Polish & Cross-Cutting Concerns

**Purpose**: Documentation, clean-code review and the manual verification that replaces tests for this feature.

- [X] T038 [P] Update README.md:
  - add a "My Goals" row to the features table (User accounts only, three columns, drag and drop, due soon and overdue highlights, Undo after completing);
  - add `userportal.goals.{userId}` to the storage keys list;
  - add the page to the project layout notes.
- [X] T039 Review all new and changed files in src/UserPortal.Web/ (Models/Goal*.cs, Services/Goal*.cs, Services/IGoal*.cs, Services/LocalStorageGoalRepository.cs, Pages/Goals.razor, Layout/MainLayout.razor) against constitution Principle V:
  - XML summaries on public members, `sealed` types, and no magic strings (use the constants from `GoalValidator`, `LocalStorageGoalRepository` and `GoalService`);
  - no unused `using`s, no commented-out code, and no `static` mutable state;
  - no `.Result`, `.Wait()` or `async void` outside Blazor event handlers.
- [X] T040 Run `dotnet build UserPortal.slnx` and confirm 0 errors and no warnings beyond the T001 baseline
- [X] T041 Run every scenario (1–24, including 10a–10c) and the account safety checks in specs/001-user-goals-board/quickstart.md, and fix any failures in the files above. Pay particular attention to:
  - Undo;
  - keyboard-only use;
  - the 100-goal board;
  - no drags while saving;
  - dark mode;
  - 4.5:1 contrast (SC-008);
  - narrow screens;
  - drag and drop in Firefox.

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: none
- **Foundational (Phase 2)**: after Setup. Blocks all stories.
- **US1 (Phase 3)**: after Foundational. Creates `Goals.razor`, which the other stories extend.
- **US2 (Phase 4)**: after US1's T021 (board rendering)
- **US3 (Phase 5)**: after US1's T021 and T015 (interface)
- **US4 (Phase 6)**: after US3's T031 (drag state), T026 (interface) and T028 (pending completion, which `MoveAsync` clears)
- **Polish (Phase 7)**: after all stories

### User Story Dependencies

```text
Foundational ──► US1 (MVP) ──┬──► US2
                             └──► US3 ──► US4
```

- US2 and US3 can be built in either order after US1. They touch different parts of
  `GoalService.cs` and `Goals.razor`, but because they share files, do them one after the other.
- US4 reuses US3's drag state and Undo clearing.

### Within Each Story

- Interface method → service implementation → page markup → CSS ([P] when only CSS)
- Tasks on the same file (`GoalService.cs`, `Goals.razor`, `app.css`) run in ID order

### Parallel Opportunities

- Phase 2: T002, T003, T004, T005 (separate model files) together, then T007 and T012 alongside T006
- US1: T013 (validator), T014 (display helper) and T018 (MainLayout) together
- US2: T024 (CSS) alongside T023 (display helper)
- US3: T032 (CSS) alongside T026–T031
- US4: T037 (CSS) alongside T033–T036
- Polish: T038 (README) alongside T039

---

## Parallel Example: Foundational and User Story 1

```text
# Foundational models together:
Task: "T002 Create GoalStatus enum in src/UserPortal.Web/Models/GoalStatus.cs"
Task: "T003 Create Goal class in src/UserPortal.Web/Models/Goal.cs"
Task: "T004 Create GoalInput in src/UserPortal.Web/Models/GoalInput.cs"
Task: "T005 Create GoalBoard record in src/UserPortal.Web/Models/GoalBoard.cs"

# User Story 1 helpers together:
Task: "T013 Create GoalValidator in src/UserPortal.Web/Services/GoalValidator.cs"
Task: "T014 Create GoalDisplay in src/UserPortal.Web/Services/GoalDisplay.cs"
Task: "T018 Add My Goals link in src/UserPortal.Web/Layout/MainLayout.razor"
```

---

## Implementation Strategy

### MVP First (User Story 1 Only)

1. Phase 1 Setup → Phase 2 Foundational
2. Phase 3 (US1): create, edit and view goals on the pastel board, saved per user
3. **Stop and check**: quickstart scenarios 1–6, 9, 17 and 18
4. Demo if ready

### Incremental Delivery

1. Foundation → US1 (MVP)
2. Add US2 → due soon and overdue highlights
3. Add US3 → complete (with Undo) and delete by drag or buttons
4. Add US4 → reorder
5. Polish → README, review, full quickstart run

---

## Notes

- No test tasks by design (constitution Principle IV, User Types exemption). The existing test
  suite is not modified.
- [P] = different files and no dependency on unfinished tasks.
- Commit after each phase checkpoint.

---

## Phase 8: Convergence

- [X] T042 CRITICAL: Add an XML `<summary>` to the public `Dispose()` member in src/UserPortal.Web/Pages/Goals.razor per Constitution V (contradicts)
- [X] T043 Handle browser storage failures in src/UserPortal.Web/Services/GoalService.cs:
  - in `ChangeAsync` and `GetBoardAsync`, catch errors from `IGoalRepository` (for example `JSException` when storage is full or disabled);
  - return `OperationResult.Failure("Your goals couldn't be saved in this browser.")` or a board with a plain-language `LoadError`, so src/UserPortal.Web/Pages/Goals.razor shows an error alert instead of Blazor's error bar;

  per FR-020 and Constitution II/VI (partial)
- [X] T044 In src/UserPortal.Web/Pages/Goals.razor and src/UserPortal.Web/wwwroot/css/app.css:
  - show an end-of-list drop marker (for example `.goal-list.drop-at-end`) while dragging over the empty space below the last New / In Progress card;
  - stop the column header and hint from running `DropAtEndAsync` (handle the end drop on the `.goal-list` element only);

  per US4/AC1 and research R7 (partial)
- [X] T045 Keep keyboard focus useful after Mark complete, Delete and Undo in src/UserPortal.Web/Pages/Goals.razor:
  - after completing, focus the Undo button;
  - after deleting or restoring, focus the next card's first button, or the column heading if none is left;

  per SC-005 and Constitution VI (partial)
- [X] T046 Remove the trailing whitespace after `OwnerId = change.OwnerId,` in src/UserPortal.Web/Services/GoalService.cs per Constitution V (contradicts)
- [X] T047 Review the small additions beyond the design files:
  - `Goal.DaysLeft` / `Goal.IsOverdue` in src/UserPortal.Web/Models/Goal.cs;
  - `GoalDisplay.BadgeCss` / `DueSoonDays` in src/UserPortal.Web/Services/GoalDisplay.cs;
  - `textarea` in the shared input styles in src/UserPortal.Web/wwwroot/css/app.css;
  - the longer overdue alert text in src/UserPortal.Web/Pages/Goals.razor.

  Either record them in specs/001-user-goals-board/data-model.md and contracts/, or remove them, per plan and contracts (unrequested)

---

## Phase 9: Convergence

- [X] T048 Update specs/001-user-goals-board/contracts/goal-service.md so `GetBoardAsync` documents both `LoadError` cases (unreadable saved data and blocked or unavailable browser storage) and the failure table lists the storage messages from src/UserPortal.Web/Services/GoalService.cs ("Your goals couldn't be loaded from this browser…" / "Your goals couldn't be saved in this browser…", with Undo kept after a failed save) per T043 and FR-020 (partial)
- [X] T049 Resolve the focus target after Delete and Undo in src/UserPortal.Web/Pages/Goals.razor: either focus the next or restored card's first action button as T045 states, or keep focusing the card (`tabindex="-1"`, named by its `aria-label`) and record that choice in specs/001-user-goals-board/contracts/goals-page-ui.md per T045 and SC-005 (partial)
---

## Phase 10: Bug fix `completed-goal-undo` (2026-12-31)

Replaces the 10-second Undo (FR-017a, T027, T028, T030) with Reopen. See .specify/bugs/completed-goal-undo/.

- [X] T050 Replace `UndoCompleteAsync` with `ReopenAsync(Guid goalId)` in src/UserPortal.Web/Services/IGoalService.cs and src/UserPortal.Web/Services/GoalService.cs, and remove `UndoWindow` and `PendingCompletion`. Reopen sets the goal Active, clears `CompletedAtUtc`, puts it at the top of New / In Progress (Overdue if expired) and keeps name, description and expiry, per FR-017a and contracts/goal-service.md
- [X] T051 In src/UserPortal.Web/Pages/Goals.razor, remove the Undo button and its timer, add a **Reopen** button (`data-test="reopen"`) to completed cards, and let completed cards be dragged onto New / In Progress to reopen them (no Delete area or Completed target during that drag), per FR-016, FR-018 and contracts/goals-page-ui.md
- [X] T052 Remove the unused `.btn-undo` styles from src/UserPortal.Web/wwwroot/css/app.css and update the My Goals row in README.md
- [X] T053 [P] Add tests/UserPortal.Tests/Services/GoalServiceReopenTests.cs for ReopenAsync (top position, details unchanged, works after other actions, expired goal goes to Overdue, active/unknown/other user's goal and access denied). This is optional under Principle IV
