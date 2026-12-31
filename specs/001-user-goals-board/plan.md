# Implementation Plan: Personal Goals Board

**Branch**: `001-user-goals-board` | **Date**: 2026-12-31 | **Spec**: [spec.md](./spec.md)

**Note**: This template is filled in by the `/speckit-plan` command; its definition describes the execution workflow.

## Summary

Add a private **My Goals** page for accounts of the User type. Users create goals (name,
optional description, expiry date), and the goals are shown on a pastel board with three
columns: New / In Progress, Completed and Overdue. Goals due within 0–2 days are highlighted;
overdue goals get the strongest warning. New / In Progress goals can be dragged to Completed or
to a Delete area, reordered and edited. Overdue and completed goals can't be dragged and use
buttons instead. After completing a goal, the user has 10 seconds to **Undo** it (clarification
2026-12-31).

Technical approach: a new `Goal` model and a `GoalService` / `LocalStorageGoalRepository` pair
behind interfaces, following the existing `User` pattern. Data is saved per user in
localStorage under `userportal.goals.{userId}`. Drag and drop uses Blazor's built-in HTML
drag events and CSS (no new packages, no JS files). The pastel colours are board-scoped CSS
variables in `app.css`. Undo is enforced in `GoalService`, which keeps the last completion in
memory with a 10-second window from `TimeProvider` (research R10). Drags are blocked while a
change is saving (R11).

## Technical Context

**Language/Version**: C# 14 on .NET 10 (`net10.0`)

**Primary Dependencies**: `Microsoft.AspNetCore.Components.WebAssembly` 10.0.* only (existing).
No new packages.

**Storage**: Browser localStorage through `IBrowserStorage`; new key `userportal.goals.{userId}`
(see [data-model.md](./data-model.md))

**Testing**: None for this feature. It is a User Types feature (constitution Principle IV), so
it is checked by hand with [quickstart.md](./quickstart.md). Existing tests are left unchanged.

**Target Platform**: Blazor WebAssembly in current desktop browsers (Edge, Chrome, Firefox);
touch devices use the buttons

**Project Type**: Single client-side web app (`src/UserPortal.Web`)

**Performance Goals**: Board updates with no visible delay for up to 100 goals per user (SC-004)

**Constraints**: Browser-only, trim-safe JSON (source-generated), keyboard usable, light and dark
mode, 4.5:1 text contrast, no new dependencies

**Scale/Scope**: 1 new page, 1 nav link, 11 new C# files, CSS additions, README update

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

| Principle | Check | Status |
|-----------|-------|--------|
| I. Browser-Only Architecture | All data through `IBrowserStorage`; key uses the `userportal.` prefix; new `GoalJsonContext` is source-generated; existing keys untouched; damaged data handled. The one inline `ondragstart` attribute is a Firefox drag fix, not storage interop. | ✅ Pass |
| II. Layered Services & DI | Rules live in `GoalService` and `GoalValidator`; the page uses `IGoalService` only. `IGoalRepository` and `IGoalService` registered as singletons in `AddUserPortalServices`. Primary-constructor injection; `TimeProvider` for today, UTC timestamps and the Undo window; `OperationResult` for failures; `Clone()` copies returned. The Undo state is an instance field on the singleton `GoalService` (like `AuthService`'s sign-in state), not `static`. | ✅ Pass |
| III. Account Safety Rules | No rule changed. Access to goals is checked in the service against `CurrentUser.Role == User`. Admin pages unaffected. | ✅ Pass |
| IV. Testing Policy | The spec marks this as a User Types feature, so no test tasks or coverage gates. Existing tests are not touched. Manual safety checks are in the quickstart. | ✅ Pass (exempt) |
| V. Clean Code & Modern C# | File-scoped namespaces, sealed classes, records for results, `DateOnly`, collection expressions, XML summaries, no magic strings (constants in `GoalValidator` and the repository), no new warnings. | ✅ Pass |
| VI. Clean UI, Validation & Alerts | Inline field errors from `GoalValidator`; the service validates again; success/error alerts with the existing classes; confirmation before delete; Undo after completing; buttons disabled and drags blocked while busy; keyboard buttons for every drag action; labelled fields; light and dark mode. | ✅ Pass |
| VII. Simplicity & Minimal Dependencies | No new packages; native drag events instead of a library; no settings or extension points. README updated with the feature and storage key. | ✅ Pass |

**Post-design re-check (after Phase 1, updated 2026-12-31 for Undo and the analysis fixes)**:
still passes. The design files add no packages, no server code and no changes to the Account
Safety Rules. Undo adds one service method and in-memory state only; nothing new is stored.
Complexity Tracking is not needed.

## Project Structure

### Documentation (this feature)

```text
specs/001-user-goals-board/
├── plan.md              # This file
├── research.md          # Phase 0: design decisions R1–R11
├── data-model.md        # Phase 1: Goal, GoalStatus, GoalInput, GoalBoard, storage
├── quickstart.md        # Phase 1: manual verification guide
├── contracts/
│   ├── goal-service.md  # IGoalService, GoalValidator, IGoalRepository, GoalDisplay
│   └── goals-page-ui.md # Route, layout, cards, drag rules, data-test names
├── checklists/
│   └── requirements.md
└── tasks.md             # Phase 2 (/speckit-tasks — not created here)
```

### Source Code (repository root)

```text
src/UserPortal.Web/
├── Models/
│   ├── Goal.cs                         # NEW stored entity + Clone()
│   ├── GoalStatus.cs                   # NEW enum Active/Completed
│   ├── GoalInput.cs                    # NEW form model + FromGoal()
│   └── GoalBoard.cs                    # NEW record: InProgress/Completed/Overdue/Today/LoadError
├── Services/
│   ├── IGoalRepository.cs              # NEW + GoalLoadResult record
│   ├── LocalStorageGoalRepository.cs   # NEW, key userportal.goals.{userId}
│   ├── GoalJsonContext.cs              # NEW source-generated JSON (string enums)
│   ├── GoalValidator.cs                # NEW static rules + GoalFieldError record
│   ├── IGoalService.cs                 # NEW
│   ├── GoalService.cs                  # NEW: access, create, edit, complete, undo, delete, move
│   ├── GoalDisplay.cs                  # NEW: urgency, labels, CSS class helpers
│   └── ServiceCollectionExtensions.cs  # CHANGED: register IGoalRepository, IGoalService
├── Pages/
│   └── Goals.razor                     # NEW /goals page: form, alerts (with Undo), board, drag and drop
├── Layout/
│   └── MainLayout.razor                # CHANGED: My Goals nav link for User accounts
└── wwwroot/css/
    └── app.css                         # CHANGED: .goals-board pastel variables, columns, cards, drag states, dark mode

README.md                               # CHANGED: features table + userportal.goals.{userId} key
```

**Structure Decision**: Keep the existing single Blazor WebAssembly project and its
`Models/`, `Services/`, `Pages/` and `Layout/` folders. No new projects. `tests/UserPortal.Tests`
is not changed (Principle IV exemption).

## Complexity Tracking

No constitution violations to justify.
