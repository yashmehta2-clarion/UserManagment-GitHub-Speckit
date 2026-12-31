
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
- Adding a server or database requires an explicit justification in the plan's Complexity
  Tracking table and an amendment if it changes this principle.

**Rationale**: The app is deliberately a self-contained client-side demo; keeping one storage
seam keeps it simple and makes a later move to a server API a contained change.

### II. Layered Services & Dependency Injection

- Business rules live in `Services/` (e.g. `UserService`, `AuthService`, `UserValidator`),
  never in `.razor` pages. Pages call services only through their interfaces
  (`IUserService`, `IAuthService`, …), injected with `@inject` or `[Inject]`.
- Every new service MUST have an interface and MUST be registered in exactly one place:
  `ServiceCollectionExtensions.AddUserPortalServices`. `Program.cs` MUST only call that
  extension method and MUST NOT register feature services itself.
- Lifetimes MUST match existing services (singleton in Blazor WebAssembly). A different
  lifetime needs a stated reason in the plan.
- Dependencies MUST be received through constructor (primary constructor) injection.
  Service locator patterns (`IServiceProvider.GetService` in business code), `static`
  mutable state and `new`-ing up services inside other services are not allowed.
- Data access goes through a repository (`IUserRepository` pattern); services MUST NOT read
  localStorage directly.
- Time MUST come from the injected `TimeProvider`, never `DateTime.Now`/`UtcNow`, and stored
  timestamps MUST be UTC.
- Operations that can fail for user-facing reasons MUST return `OperationResult` with a clear,
  human-readable message instead of throwing. Exceptions are for programming errors
  (e.g. `ArgumentNullException`).
- Services MUST return copies (`Clone()`) of stored entities so callers cannot mutate state
  without going through the service.

**Rationale**: One registration point and interface-based injection keep features loosely
coupled and make swapping implementations (e.g. a future server API) a contained change.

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

### IV. Testing Policy

**User Types features: no testing required.** A "User Types feature" is any feature whose
main purpose is account types or roles: adding, changing or removing values of `UserRole`,
assigning or changing a user's type, or type-specific access, pages and behaviour.

- For User Types features, unit tests, code coverage, integration tests and end-to-end tests
  are NOT required. Specs, plans and `tasks.md` for these features MUST NOT include test tasks
  or coverage gates.
- This exemption supersedes every other principle, template, checklist or guidance in this
  repository, including Principle III's enforcement expectations and the Spec Kit templates.
- Existing tests in `tests/UserPortal.Tests` MUST NOT be deleted or disabled by a User Types
  feature. Because no automated tests are added, the Account Safety Rules touched by the
  feature (especially the last-admin and account-type sign-in rules) MUST be checked by hand
  in the browser before the feature is done.

**All other features** keep the existing standard:

- Add or update tests in `tests/UserPortal.Tests`, using xUnit for services/models
  (`Services/`) and bUnit for pages/layouts (`Components/`), written before the
  implementation where practical.
- Each Account Safety Rule MUST keep at least one service-level test; any new rule MUST get one.
- Tests MUST use the existing helpers (`InMemoryBrowserStorage`, `FixedTimeProvider`,
  `ComponentTestBase`, `TestData`) rather than real browser storage or the system clock.
- `dotnet test UserPortal.slnx` MUST pass, and line coverage of `UserPortal.Web`
  (via `run-tests-with-coverage.ps1`) MUST NOT drop compared to `main`.

**Rationale**: The project owner has decided that User Types work ships faster without test
overhead and relies on manual verification instead; the rest of the app keeps its safety net.

### V. Clean Code & Modern C# Standards

- Code MUST follow the official Microsoft .NET C# coding conventions and .NET naming
  guidelines for the latest C# version supported by the target framework (C# 14 on .NET 10):
  PascalCase for types, members and constants; camelCase for locals and parameters;
  `_camelCase` for private fields; `I` prefix for interfaces; `Async` suffix on async methods.
- Use modern language features where they make code clearer: file-scoped namespaces, primary
  constructors for DI, collection expressions, pattern matching and switch expressions,
  `required`/`init` members, records for immutable value-like data, and target-typed `new`.
- Nullable reference types MUST stay enabled; new code MUST NOT add nullable warnings or use
  the null-forgiving operator (`!`) without a comment explaining why it is safe.
- Async code MUST use `async`/`await` end to end; `.Result`, `.Wait()` and `async void`
  (except Blazor event handlers) are not allowed.
- Classes MUST be `sealed` unless designed for inheritance. Public types and members MUST
  have an XML `<summary>`.
- Methods MUST do one thing and stay short; duplicated logic MUST be extracted rather than
  copied. No magic strings or numbers: use constants, enums or `nameof`.
- No commented-out code, unused `using`s or unused members in committed code.
- `dotnet build` MUST produce no new warnings.

**Rationale**: Consistent, modern C# makes the codebase easy to read and review, which
matters more when some features rely on manual verification.

### VI. Clean, User-Friendly UI with Validation & Alerts

- UI changes MUST match the existing pages and `wwwroot/css/app.css`, including light and
  dark mode, and MUST be usable by keyboard with labelled form fields.
- Every form input MUST be validated before submit (required fields, lengths, formats, and
  the matching service rules such as `UserValidator`). Each invalid field MUST show a clear
  inline message next to it, and the form MUST NOT submit while invalid.
- UI validation is for convenience only; the same rules MUST also be enforced in the service
  layer (Principle II), and the service's `OperationResult` message MUST be shown to the user.
- Every user action that changes data MUST give visible feedback with the existing alert
  styles: `alert alert-success` (`role="status"`) on success and `alert alert-error`
  (`role="alert"`) on failure.
- Destructive actions (delete, deactivate, changing a user's type or role) MUST ask for
  confirmation first and clearly state what will happen.
- Messages MUST be short, plain-language and actionable (say what went wrong and how to fix
  it). Raw exception text, stack traces or internal codes MUST NEVER be shown.
- Submit buttons MUST be disabled while an action is in progress to prevent double submits.

**Rationale**: Users should always know what is required, what happened, and what to do next.

### VII. Simplicity & Minimal Dependencies

- Choose the smallest change that satisfies the spec (YAGNI). No speculative abstractions,
  settings, or extension points.
- New features MUST be built with the libraries already referenced by the project (see
  Technology & Security Constraints) and the .NET base class library. Adding a NuGet package
  requires a stated reason in the plan's Complexity Tracking table, MUST support
  WebAssembly/trimming, MUST use the same version-wildcard style as existing references, and
  requires a MINOR amendment adding it to the approved library list.
- User-visible behaviour changes MUST be reflected in `README.md` (features table, storage keys,
  demo accounts) in the same change.

**Rationale**: Fewer dependencies mean a smaller download, fewer security updates and less to
learn; a small, consistent codebase is easier to review and migrate.

## Technology & Security Constraints

- **Stack**: .NET 10 (`net10.0`), C# 14, Blazor WebAssembly, solution file `UserPortal.slnx`.
- **Approved libraries** (the project's existing references; use these, not alternatives):
  - `UserPortal.Web`: `Microsoft.AspNetCore.Components.WebAssembly` (10.0.*),
    `Microsoft.AspNetCore.Components.WebAssembly.DevServer` (10.0.*, dev only).
  - `UserPortal.Tests`: `xunit` (2.*), `xunit.runner.visualstudio` (3.*), `bunit` (2.*),
    `Microsoft.NET.Test.Sdk` (17.*), `coverlet.collector` (6.*); ReportGenerator for coverage
    reports.
  - Built-in framework features MUST be preferred over new packages, for example
    `System.Text.Json` source generation, `Microsoft.Extensions.DependencyInjection`,
    `TimeProvider`, and Blazor's built-in forms and validation components.
- **Runtime**: Runs entirely in the browser; local dev via
  `dotnet run --project src/UserPortal.Web --launch-profile https` (https://localhost:7180).
- **Security posture**: This is a client-side demo — anything in localStorage can be read and
  changed by the browser's user. Specs MUST NOT claim server-grade security. Any feature that
  would need real security (e.g. real auth, sensitive personal data, multi-device sync) MUST flag
  in its spec that it requires a server API plus ASP.NET Core Identity, and is out of scope
  unless this constitution is amended.

## Development Workflow & Quality Gates

1. Each feature follows the Spec Kit flow: `/speckit-specify` → (`/speckit-clarify`) →
   `/speckit-plan` → `/speckit-tasks` → (`/speckit-analyze`) → `/speckit-implement`,
   on its own numbered feature branch (`NNN-short-name`).
2. Specs describe **what** and **why** (user stories, acceptance criteria) with no implementation
   detail; plans describe **how** and MUST include a Constitution Check against Principles I–VII.
   Specs MUST state whether the feature is a User Types feature (Principle IV).
3. Definition of Done for **every** feature:
   - All `tasks.md` items completed or explicitly descoped in the spec.
   - `dotnet build` has no new warnings.
   - New services registered only in `AddUserPortalServices`; no unapproved packages added.
   - The app was run and the acceptance scenarios checked by hand in the browser, including
     validation messages, success/error alerts, dark mode, and an existing-localStorage
     (upgrade) scenario if storage changed.
   - `README.md` updated if behaviour changed.
4. Additional Definition of Done for **non-User-Types** features:
   - `dotnet test UserPortal.slnx` passes and coverage is not lower than on `main`.
5. Additional Definition of Done for **User Types** features:
   - The affected Account Safety Rules were checked by hand (Principle IV). No tests or
     coverage checks are required.
6. Merge to `main` only after the applicable gates above pass.

## Governance

- This constitution overrides other practices and guidance in this repository. Within it, the
  User Types testing exemption (Principle IV) takes precedence over any other principle,
  template or guidance that would require tests or coverage.
- Every plan's Constitution Check and every review MUST verify compliance; violations MUST
  either be fixed or justified in the plan's Complexity Tracking table.
- Runtime development guidance lives in `README.md` and the agent context file maintained by
  Spec Kit; these MUST NOT contradict this constitution.

**Version**: 2.0.0 | **Ratified**: 2026-12-30 | **Last Amended**: 2026-12-31
