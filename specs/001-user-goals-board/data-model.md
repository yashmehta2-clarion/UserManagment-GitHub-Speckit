# Data Model: Personal Goals Board

**Feature**: [spec.md](./spec.md) | **Research**: [research.md](./research.md)

## Goal (stored)

`src/UserPortal.Web/Models/Goal.cs`: a sealed class with a `Clone()` method, like `User`.

| Field | Type | Required | Rules |
|-------|------|----------|-------|
| `Goal.Id` | `Guid` | yes | New `Guid` on create; never changes. |
| `Goal.OwnerId` | `Guid` | yes | `User.Id` of the signed-in User account that created it. Set by the service, never from input. |
| `Goal.Name` | `string` | yes | Trimmed; 1–`GoalValidator.MaxNameLength` (100) characters; whitespace-only is invalid. Duplicates allowed. |
| `Goal.Description` | `string?` | no | Trimmed; empty becomes `null`; at most `GoalValidator.MaxDescriptionLength` (500) characters. |
| `Goal.ExpiryDate` | `DateOnly` | yes | On create and edit: must be today or later (user's local date). |
| `Goal.Status` | `GoalStatus` | yes | `Active` on create. Stored as text ("Active", "Completed"). |
| `Goal.SortOrder` | `int` | yes | Position in New / In Progress (0 = top). Only meaningful while `Status == Active`. |
| `Goal.CreatedAtUtc` | `DateTime` | yes | UTC, from `TimeProvider`. |
| `Goal.CompletedAtUtc` | `DateTime?` | when completed | UTC, set when status becomes `Completed`; otherwise `null`. |

## GoalStatus (stored)

`src/UserPortal.Web/Models/GoalStatus.cs`

| Value | Meaning |
|-------|---------|
| `Active` = 0 | New / In Progress (may be shown as Overdue, see below) |
| `Completed` = 1 | Done; shown in Completed |

## GoalInput (form model, not stored)

`src/UserPortal.Web/Models/GoalInput.cs`: holds the form values for create and edit.

| Field | Type | Notes |
|-------|------|-------|
| `GoalInput.Name` | `string` | Validated against `Goal.Name` rules. |
| `GoalInput.Description` | `string?` | Validated against `Goal.Description` rules. |
| `GoalInput.ExpiryDate` | `DateOnly?` | `null` = not entered → "Expiry date is required." Otherwise `Goal.ExpiryDate` rules. |

`GoalInput.FromGoal(Goal)` fills the edit form.

## Derived values (never stored)

Worked out every time the board is built, from an `Active` goal and today's date
(see research R4). `daysLeft = ExpiryDate.DayNumber - today.DayNumber`.

| Value | Rule |
|-------|------|
| Column **Overdue** | `Status == Active` and `daysLeft < 0` |
| Column **New / In Progress** | `Status == Active` and `daysLeft >= 0` |
| Column **Completed** | `Status == Completed` |
| Urgency **Due soon** | In New / In Progress with `0 <= daysLeft <= 2` |
| Days overdue | `-daysLeft` for Overdue goals |

`Goal.DaysLeft(today)` and `Goal.IsOverdue(today)` apply these rules in one place, so the
service and the page never repeat the date maths.

`GoalUrgency` enum (`Normal`, `DueSoon`, `Overdue`), the `DueSoonDays = 2` constant and the labels ("Due today", "Due tomorrow",
"Due in 2 days", "Overdue by N day(s)") live in `Services/GoalDisplay.cs`, like `UserDisplay`.

## GoalBoard (service result, not stored)

`src/UserPortal.Web/Models/GoalBoard.cs`: a sealed record returned by `IGoalService.GetBoardAsync`.

| Field | Type | Contents |
|-------|------|----------|
| `GoalBoard.InProgress` | `IReadOnlyList<Goal>` | Active, not overdue, ordered by `SortOrder` |
| `GoalBoard.Completed` | `IReadOnlyList<Goal>` | Ordered by `CompletedAtUtc` descending |
| `GoalBoard.Overdue` | `IReadOnlyList<Goal>` | Ordered by `ExpiryDate` ascending (most overdue first) |
| `GoalBoard.Today` | `DateOnly` | The date used to build the board (for labels) |
| `GoalBoard.LoadError` | `string?` | Set when stored data could not be read |

All goals in a `GoalBoard` are copies (`Clone()`).

## State transitions

```text
            create
              │
              ▼
   ┌──── Active (New / In Progress) ──── edit / reorder (stays Active)
   │          │                 │   ▲
   │   date passes   complete   │   │ reopen (button or drag, any time; goes to the top)
   │          ▼    (drag/button)▼   │
   │   Active (shown as   ──►  Completed ──► delete
   │   Overdue)   complete      │
   │          ▲  (button only)  │
   │          └──── reopen ─────┘ (if the expiry date has passed)
   └─ delete ─┴─ delete ──────────────► removed (permanent)
```

- Overdue → New / In Progress: not possible by the user (the expiry date cannot be edited on an
  overdue goal).
- Completed → Active: through `ReopenAsync` at any time (bug `completed-goal-undo`, 2026-12-31).
  Reopen clears `Goal.CompletedAtUtc` and sets `Goal.SortOrder` to 0 (top of New / In Progress),
  renumbering the others. Name, description and expiry date are not changed. No new stored
  fields: the stored JSON shape is unchanged. (The earlier in-memory `PendingCompletion` /
  10-second Undo was removed.)
- Completed → anything else except reopen or delete: not allowed.
- Edit: only when in New / In Progress (Active and not overdue).
- Reorder: only within New / In Progress.

## Relationships

- `Goal.OwnerId` → `User.Id` (many goals to one user). Only users with `User.Role == UserRole.User`
  own goals.
- Goals of deleted users stay in storage but are never shown (spec assumption).

## Storage

| Key | Value | Serializer |
|-----|-------|------------|
| `userportal.goals.{User.Id}` | JSON array of `Goal` | `GoalJsonContext.Default.ListGoal` (source-generated, string enums) |

Example value:

```json
[
  {
    "Id": "3f1c…",
    "OwnerId": "9a2b…",
    "Name": "Finish onboarding course",
    "Description": "All 5 modules",
    "ExpiryDate": "2027-01-02",
    "Status": "Active",
    "SortOrder": 0,
    "CreatedAtUtc": "2026-12-31T09:15:00Z",
    "CompletedAtUtc": null
  }
]
```

Missing key → empty board. JSON that cannot be read → empty board plus `GoalBoard.LoadError`.
Existing keys `userportal.users` and `userportal.session` are not changed.
