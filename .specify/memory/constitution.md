<!--
Sync Impact Report
- Version change: (template) → 1.0.0
- Added principles: I. Browser-Only Architecture, II. Layered Services Behind Interfaces,
  III. Account Safety Rules, IV. Test-First with Coverage, V. Simplicity & Consistency
- Added sections: Technology & Security Constraints, Development Workflow & Quality Gates, Governance
- Templates to check: .specify/templates/plan-template.md (Constitution Check gates),
  .specify/templates/tasks-template.md (tests-first ordering) — no edits required
- Deferred TODOs: none
-->

# UserPortal Constitution

## Core Principles

### I. Browser-Only Architecture

UserPortal is a .NET 10 Blazor WebAssembly app with no backend.

- All data MUST be stored in the browser's localStorage and accessed only through
  `IBrowserStorage` (`LocalStorageService`). Components and services MUST NOT call
  JS interop for storage directly.
- Storage keys MUST use the `userportal.` prefix (e.g. `userportal.users`, `userportal.session`).
  A new key, or a change to the shape of stored JSON, MUST be listed in the plan's data model,
  and existing stored data MUST keep loading (tolerate missing/old fields or migrate on read).
- JSON serialization MUST use the source-generated `UserJsonContext` (add new types to it),
  so the app stays trim-safe for WebAssembly.
- Adding a server, database, or third-party package requires an explicit justification in the
  plan's Complexity Tracking table and an amendment if it changes this principle.

**Rationale**: The app is deliberately a self-contained client-side demo; keeping one storage
seam keeps it testable and makes a later move to a server API a contained change.

### II. Layered Services Behind Interfaces

- Business rules live in `Services/` (e.g. `UserService`, `AuthService`, `UserValidator`),
  never in `.razor` pages. Pages call services through their interfaces
  (`IUserService`, `IAuthService`, …).
- Every new service MUST have an interface and be registered in
  `ServiceCollectionExtensions.AddUserPortalServices` (singleton lifetime, matching existing services).
- Data access goes through a repository (`IUserRepository` pattern); services MUST NOT read
  localStorage directly.
- Time MUST come from the injected `TimeProvider`, never `DateTime.Now`/`UtcNow`, and stored
  timestamps MUST be UTC.
- Operations that can fail for user-facing reasons MUST return `OperationResult` with a clear,
  human-readable message instead of throwing. Exceptions are for programming errors
  (e.g. `ArgumentNullException`).
- Services MUST return copies (`Clone()`) of stored entities so callers cannot mutate state
  without going through the service.

**Rationale**: This mirrors the existing design and is what lets the test project swap in
`InMemoryBrowserStorage` and `FixedTimeProvider`.

### III. Account Safety Rules (NON-NEGOTIABLE)

These rules MUST hold after every feature and MUST be enforced in the service layer
(not only in the UI):

- A user cannot deactivate or delete their own account.
- The last active admin cannot be deleted, deactivated, or downgraded to a normal user.
- Usernames and emails are unique, compared case-insensitively after trimming.
- Passwords need at least 8 characters with an upper-case letter, a lower-case letter and a digit
  (`UserValidator`).
- Inactive accounts cannot sign in, and the selected account type must match the account's role.
- Admin-only pages (`/admin/*`) MUST check the admin role; hiding a link is not enough.
- Passwords MUST only be stored as salted hashes via `IPasswordHasher`; plain-text passwords
  MUST NEVER be stored, logged, or displayed.

A feature that needs to change any of these rules MUST say so explicitly in its spec, and the
change requires a constitution amendment.

**Rationale**: These are the app's core promises to its users; regressions here are the
most damaging kind of bug.

### IV. Test-First with Coverage

- Every feature MUST add or update tests in `tests/UserPortal.Tests`, using xUnit for
  services/models (`Services/`) and bUnit for pages/layouts (`Components/`).
- Tests for new behaviour SHOULD be written before the implementation and seen to fail first
  (tests come before implementation in `tasks.md`).
- Each Account Safety Rule (Principle III) MUST have at least one service-level test, and
  any new rule a feature adds MUST get one too.
- Tests MUST use the existing helpers (`InMemoryBrowserStorage`, `FixedTimeProvider`,
  `ComponentTestBase`, `TestData`) rather than real browser storage or the system clock.
- `dotnet test UserPortal.slnx` MUST pass with zero failures before a feature is done, and
  line coverage of `UserPortal.Web` (via `run-tests-with-coverage.ps1`) MUST NOT drop
  compared to `main`. Only code that truly needs a real browser (like `Program.cs`) may be
  excluded, and the exclusion MUST be documented.

**Rationale**: The project already ships with a full xUnit + bUnit suite and coverage
reporting; new work must keep that standard.

### V. Simplicity & Consistency

- Choose the smallest change that satisfies the spec (YAGNI). No speculative abstractions,
  settings, or extension points.
- Follow the existing code style: nullable reference types enabled, file-scoped namespaces,
  `sealed` classes by default, primary constructors for DI, XML `<summary>` on public types.
- UI changes MUST match the existing pages and `wwwroot/css/app.css`, including light and
  dark mode, and MUST be usable by keyboard with labelled form fields.
- User-visible behaviour changes MUST be reflected in `README.md` (features table, storage keys,
  demo accounts) in the same change.

**Rationale**: A small, consistent codebase is easier to review, test, and eventually migrate.

## Technology & Security Constraints

- **Stack**: .NET 10 (`net10.0`), C#, Blazor WebAssembly (`Microsoft.AspNetCore.Components.WebAssembly`),
  solution file `UserPortal.slnx`. Tests: xUnit 2, bUnit 2, coverlet + ReportGenerator.
- **Runtime**: Runs entirely in the browser; local dev via
  `dotnet run --project src/UserPortal.Web --launch-profile https` (https://localhost:7180).
- **Security posture**: This is a client-side demo — anything in localStorage can be read and
  changed by the browser's user. Specs MUST NOT claim server-grade security. Any feature that
  would need real security (e.g. real auth, sensitive personal data, multi-device sync) MUST flag
  in its spec that it requires a server API plus ASP.NET Core Identity, and is out of scope
  unless this constitution is amended.
- **Dependencies**: Prefer the .NET base class library. New NuGet packages need a stated reason,
  must support WebAssembly/trimming, and use the same version-wildcard style as existing references.

## Development Workflow & Quality Gates

1. Each feature follows the Spec Kit flow: `/speckit-specify` → (`/speckit-clarify`) →
   `/speckit-plan` → `/speckit-tasks` → (`/speckit-analyze`) → `/speckit-implement`,
   on its own numbered feature branch (`NNN-short-name`).
2. Specs describe **what** and **why** (user stories, acceptance criteria) with no implementation
   detail; plans describe **how** and MUST include a Constitution Check against Principles I–V.
3. Definition of Done for a feature:
   - All `tasks.md` items completed or explicitly descoped in the spec.
   - `dotnet build` has no new warnings; `dotnet test UserPortal.slnx` passes.
   - Coverage is not lower than on `main`.
   - The app was run and the feature's acceptance scenarios checked by hand in the browser,
     including dark mode and an existing-localStorage (upgrade) scenario if storage changed.
   - `README.md` updated if behaviour changed.
4. Merge to `main` only after the gates above pass.

## Governance

- This constitution overrides other practices and guidance in this repository. Every plan's
  Constitution Check and every review MUST verify compliance; violations MUST either be fixed or
  justified in the plan's Complexity Tracking table.
- Amendments are made through `/speckit-constitution`, with a Sync Impact Report, a version bump
  and an updated Last Amended date:
  - **MAJOR**: removing or redefining a principle or an Account Safety Rule.
  - **MINOR**: adding a principle/section or materially expanding guidance.
  - **PATCH**: clarifications and wording fixes with no change in meaning.
- Runtime development guidance lives in `README.md` and the agent context file maintained by
  Spec Kit; these MUST NOT contradict this constitution.

**Version**: 1.0.0 | **Ratified**: 2026-12-30 | **Last Amended**: 2026-12-30
