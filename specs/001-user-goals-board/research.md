# Research: Personal Goals Board

**Feature**: [spec.md](./spec.md) | **Plan**: [plan.md](./plan.md) | **Date**: 2026-12-31

The Technical Context had no open unknowns (stack, storage and patterns are fixed by the
constitution and the existing code). This file records the design decisions made for the
parts of the feature that are new to the codebase.

## R1. Drag and drop without new libraries

- **Decision**: Use the browser's native HTML drag-and-drop events through Blazor's built-in
  event bindings (`@ondragstart`, `@ondragenter`, `@ondragover`, `@ondragleave`, `@ondrop`,
  `@ondragend`). Only New / In Progress cards get `draggable="true"`; Completed and Overdue cards
  get `draggable="false"`. Valid drop zones use `@ondragover:preventDefault`; invalid ones
  (the Overdue column) do not, so the browser shows "not allowed" and no drop fires.
- **Firefox**: some Firefox versions only start a drag after `dataTransfer.setData` is called.
  Blazor cannot call it from C#, so the card list wrapper gets a plain inline attribute
  `ondragstart="event.dataTransfer.setData('text/plain', '')"`. The event bubbles up to it from
  the card. This is one line of markup, not a script file or JS interop.
- **Rationale**: Constitution Principle VII (minimal dependencies) and the approved-library list.
  Native events are enough for moving cards between three columns and reordering one column.
- **Alternatives considered**: Third-party Blazor drag-and-drop packages (rejected: new
  dependency, needs an amendment). A custom JS interop module with pointer events (rejected:
  more code, and it adds JS interop the constitution keeps to storage only).
- **Known limit**: native drag and drop does not work with touch on most mobile browsers. The
  spec already requires buttons for every action (FR-018), which covers touch and keyboard.

## R2. Smooth drag feedback (opacity)

- **Decision**: The page keeps `draggingGoalId` and `dragOverZone` state. The dragged card gets
  `.is-dragging` (`opacity: .45; transform: scale(.98)`). While a drag is active, valid targets
  get `.is-drop-target` (dashed outline), and the zone under the pointer gets `.is-drag-over`
  (stronger tint). When reordering, the card being hovered gets `.drop-before` (a thick top
  border marking where the goal will land). All of these use `transition: opacity .15s, transform
  .15s, background-color .15s, outline-color .15s`. `@media (prefers-reduced-motion: reduce)`
  turns the transitions off.
- **Rationale**: Gives the "smooth, with some opacity" feel the user asked for, using CSS only.
- **Alternatives considered**: Custom drag images (needs JS); animating card positions (FLIP)
  (needs JS and adds complexity).

## R3. Storage layout

- **Decision**: One localStorage key per user: `userportal.goals.{userId}` (the user's `Guid` in
  "D" format), holding that user's goals as a JSON array. Serialized with a new
  source-generated `GoalJsonContext` (string enums), following `UserJsonContext`.
- **Rationale**: Keeps every user's data separate, so reading one user's goals never loads
  anyone else's (FR-003). Existing keys (`userportal.users`, `userportal.session`) are untouched
  (FR-023). Uses the required `userportal.` prefix.
- **Damaged data**: if the JSON cannot be read, the repository reports it, and the board opens
  empty with an error alert. The bad value is only replaced when the user next saves a change.
- **Alternatives considered**: One shared `userportal.goals` key for all users (rejected: every
  read loads all users' goals and has to filter them). Adding goals to the `User` record
  (rejected: changes the shape of `userportal.users` and mixes concerns).

## R4. Dates, "today" and overdue

- **Decision**: `ExpiryDate` is a `DateOnly` (no time). "Today" is
  `DateOnly.FromDateTime(timeProvider.GetLocalNow().DateTime)`, the user's local calendar date
  from the injected `TimeProvider`. Days left = `ExpiryDate.DayNumber - today.DayNumber`.
  - `daysLeft < 0` → Overdue (if not completed)
  - `0 ≤ daysLeft ≤ 2` → Due soon ("Due today" / "Due tomorrow" / "Due in 2 days")
  - `daysLeft > 2` → normal
- `CreatedAtUtc` and `CompletedAtUtc` are stored in UTC (constitution Principle II).
- **Rationale**: matches the spec's date-only rule and the clarification (0–2 days left). Blazor
  WebAssembly uses the browser's time zone for local time, so "today" matches the user's
  calendar. Overdue is worked out every time the board is built and never stored, so it can't
  go stale.
- **Alternatives considered**: storing a `DateTime` expiry (rejected: time-zone edge cases for a
  date-only field). Storing an "Overdue" status (rejected: would need a background job to update it).

## R5. Validation shared by form and service

- **Decision**: A static `GoalValidator` (same style as `UserValidator`) with
  `MaxNameLength = 100`, `MaxDescriptionLength = 500` and
  `Validate(GoalInput input, DateOnly today)`. It returns a list of `(Field, Message)` errors,
  one per invalid field. The page calls it on submit to show messages next to each field, and
  `GoalService` calls it again before saving, so the rules are enforced in the service
  (Principle VI).
- **Rationale**: one source of truth for the rules. Inline messages per field. No duplicated
  DataAnnotations rules (the "today or later" rule needs the injected clock anyway).
- **Alternatives considered**: `EditForm` + `DataAnnotationsValidator` (rejected: can't express
  "today or later" with the injected `TimeProvider` without a custom attribute, and the rules
  would live in two places).

## R6. Who can use the board (service-level enforcement)

- **Decision**: `GoalService` takes `IAuthService` and uses `CurrentUser` itself. Its methods
  take no owner id, so no caller can pass another user's id. Every method returns
  `OperationResult.Failure("My Goals is only available to signed-in User accounts.")` unless the
  current user is signed in with `Role == UserRole.User`. The page also checks the role, and
  `MainLayout` shows the nav link only for User accounts.
- **Rationale**: FR-001–FR-003 and the clarification (User accounts only), enforced in the
  service layer, not only by hiding a link (Principle III style).
- **Alternatives considered**: passing `ownerId` from the page (rejected: lets a page bug act on
  another user's data).

## R7. Ordering

- **Decision**: Each goal has an integer `SortOrder`. Only New / In Progress goals that are not
  overdue are shown in order (ascending). New goals are inserted at position 0. Reordering moves
  the goal to its target index in that visible list and renumbers those goals 0..n-1. Overdue
  goals keep their old `SortOrder` but are left out, so the rest keep their relative order
  (story 4, scenario 4). Completed goals are sorted by `CompletedAtUtc` (newest first) and
  Overdue goals by `ExpiryDate` (oldest first), as in FR-013.
- **Rationale**: Simple, and the order survives reloads (FR-022).

## R8. Delete confirmation for buttons and drag

- **Decision**: A single "pending delete" state. Both the Delete button and dropping on the
  Delete area set it, and a confirm bar appears above the board: "Delete '<name>'? This can't be
  undone." with **Delete** and **Cancel** buttons. Keyboard focus moves to Cancel.
- **Rationale**: FR-019 and the constitution rule on confirming destructive actions. Uses the
  same Yes/No confirm style as `ManageUsers.razor`, with no browser `confirm()` popup or JS.

## R10. Undo after completing (clarification 2026-12-31)

- **Decision**: `GoalService` remembers the **last completion** in memory as a private
  `PendingCompletion(Guid OwnerId, Guid GoalId, int PreviousIndex, DateTimeOffset CompletedAt)`,
  set by `CompleteAsync`. `PreviousIndex` is the goal's position in the visible New / In
  Progress list, or -1 if it was overdue. `UndoCompleteAsync(goalId)` succeeds only when:
  - the pending completion matches the current owner and that goal;
  - `TimeProvider` now − `CompletedAt` ≤ `GoalService.UndoWindow` (10 seconds).

  It then:
  - sets the goal back to `Active` and clears `CompletedAtUtc`;
  - reinserts the goal at `PreviousIndex` (clamped) and renumbers, unless the goal is overdue,
    in which case it just goes back to the Overdue column;
  - clears the pending completion.

  Every other successful change (create, edit, delete, move, another complete) also clears it.
  The owner check means a different user signing in on the same tab can't use it.
- **Page side**: the success alert shows an **Undo** button. The page starts a 10-second
  `Task.Delay` with a `CancellationTokenSource` and hides the button when it ends or when the
  user does anything else. The page implements `IDisposable` to cancel the delay.
- **Rationale**: FR-017a. Keeping the rule in the service means Undo can't be used as a general
  "reopen" (FR-017), and the injected `TimeProvider` keeps the window consistent. Instance state
  on a singleton is allowed; Principle II only bans `static` mutable state, and `AuthService`
  already keeps sign-in state this way.
- **Alternatives considered**:
  - The page passes the previous index and the service trusts it (rejected: that would let any
    caller reopen any completed goal).
  - Storing an undo record in localStorage (rejected: Undo should end on reload, per the spec's
    edge case).
  - A confirmation before completing (rejected by the user in the clarification).

## R11. No drags while a change is saving (analysis U2)

- **Decision**: While the page's `busy` flag is set, every card renders `draggable="false"`,
  and drop handlers return without doing anything. Together with the disabled buttons
  (FR-020), this stops two saves of the same goal list from running at once.

## R9. Pastel colour scheme

- **Decision**: Board-scoped CSS custom properties on `.goals-board` in `wwwroot/css/app.css`,
  with dark values inside the existing `@media (prefers-color-scheme: dark)` block. The rest of
  the app is unchanged.

| Role | Light | Dark |
|------|-------|------|
| Board background | `#f6f4fb` (lavender mist) | `#1c1b26` |
| New / In Progress column | `#e8f0fe`, border `#c9dafb` | `#1d2940`, border `#2e4370` |
| Completed column | `#e7f6ee`, border `#bfe6d0` | `#17302a`, border `#24543f` |
| Overdue column | `#fdecec`, border `#f6c9c9` | `#3a1f25`, border `#6b2c36` |
| Card | `#ffffff` + soft shadow | `#262534` |
| Due soon card | background `#fff5de`, left border `#f59e0b`, label `#92400e` | `#3a2e14`, `#f59e0b`, `#fcd34d` |
| Overdue card | 2px border `#dc2626`, badge `#b91c1c` / white text | `#f87171`, badge `#7f1d1d` / `#fee2e2` |
| Delete area | `#fff1f2`, dashed `#fda4af` | `#3a1f25`, dashed `#9f3a4a` |

- Body text on all backgrounds uses the existing `--text` variable. All pairs above were chosen
  to meet the 4.5:1 contrast level for normal text (SC-008). This is checked by hand with the
  browser's contrast checker during the quickstart run.
- **Rationale**: FR-012a/FR-012b. Gives each column a clearly different soft colour, keeps
  overdue the strongest signal, and uses existing variables where possible.
