# User Portal

A .NET 10 Blazor WebAssembly app with sign-in for two account types and an admin user grid.
All data is kept in the browser's **localStorage** and updated on every create, edit,
activate/deactivate and delete.

## Features

| Area | What it does |
| --- | --- |
| Sign in | Choose **Normal user** or **Admin**, then sign in. The account type must match the account. Inactive accounts cannot sign in. The session survives a page refresh. |
| Dashboard (`/home`) | Profile card for every signed-in user; admins also get a link to user management. |
| Users (`/admin/users`, admins only) | Grid with search, status filter and totals. **Add user** form, **inline edit** (name, username, email, role, optional new password), **Active / Inactive** switch, **Delete** with inline confirmation. |
| My Goals (`/goals`, normal users only) | Private goals board. Add or edit a goal (name, optional description, expiry date) with messages next to each field. Goals sit on a pastel board in three columns: **New / In Progress**, **Completed** and **Overdue**. Goals due within 2 days are highlighted; overdue goals get a red warning and a count alert. Drag goals to Completed or to the Delete area, or up and down to reorder; overdue goals can't be dragged. A completed goal can be reopened at any time with **Reopen** or by dragging it back to New / In Progress; it returns to the top with its details unchanged. Every action also has a keyboard-friendly button, and deletes are confirmed. |
| Safety rules | You cannot deactivate or delete yourself, and the last active admin cannot be removed, deactivated or downgraded. Usernames and emails are unique. Passwords need 8+ characters with upper case, lower case and a digit. |

Demo accounts (created on first run):

| Type | Username | Password |
| --- | --- | --- |
| Admin | `admin` | `Admin@123` |
| Normal user | `user` | `User@123` |

## Requirements

- .NET 10 SDK (`dotnet --version` should start with `10.`)
- Visual Studio 2026, VS Code with C# Dev Kit, or Rider

## Run the app

```powershell
dotnet run --project src/UserPortal.Web --launch-profile https
```

Open https://localhost:7180. In Visual Studio, open `UserPortal.slnx`, set **UserPortal.Web** as the startup project and press F5.

## Run the tests and see coverage

```powershell
dotnet test UserPortal.slnx
```

With a coverage report (installs the free ReportGenerator tool the first time):

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\run-tests-with-coverage.ps1
```

The HTML report is written to `TestResults/CoverageReport/index.html`.
`Program.cs` (host start-up) and `App.razor` (router shell) are excluded from coverage because
they only run in a real browser.

## Project layout

```
UserPortal.slnx
src/UserPortal.Web/            Blazor WebAssembly app
  Models/                      User, UserRole, UserInput, OperationResult, Goal, GoalStatus, GoalInput, GoalBoard
  Services/                    localStorage access, password hashing, repositories, user, auth and goal services
  Layout/                      MainLayout (top bar, navigation), LoginLayout
  Pages/                       Login, Dashboard, ManageUsers, Goals
  wwwroot/                     index.html, css/app.css (light and dark mode), favicon
tests/UserPortal.Tests/        xUnit + bUnit tests
  Services/                    service and model tests
  Components/                  page and layout tests with bUnit
  Helpers/                     in-memory localStorage, fixed clock, bUnit base class
coverlet.runsettings           coverage settings
run-tests-with-coverage.ps1    tests + HTML coverage report
```

## Where the data is stored

Open the browser's developer tools → **Application** → **Local storage**:

- `userportal.users` holds all users as JSON (passwords are salted SHA-256 hashes, never plain text)
- `userportal.session` holds the signed-in user's id
- `userportal.goals.{userId}` holds one user's goals as JSON (one key per user)

To reset to the demo accounts, delete the `userportal.users` and `userportal.session` keys and
refresh. Delete a `userportal.goals.…` key to clear that user's goals.

## Important limitation

This is a client-side demo. Anything in localStorage can be read and changed by whoever uses the
browser, so this is not real security. For production, move users, passwords and sign-in to a
server API with a database and ASP.NET Core Identity.
