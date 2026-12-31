# Quickstart: Verify the Personal Goals Board

This is a User Types feature, so there are no automated tests (constitution Principle IV). This
guide is the manual check that proves the feature works. References:
[spec.md](./spec.md), [data-model.md](./data-model.md),
[contracts/goals-page-ui.md](./contracts/goals-page-ui.md).

## Prerequisites

- .NET 10 SDK
- A desktop browser (Edge or Chrome, plus Firefox for the drag check)

## Run

```powershell
dotnet build UserPortal.slnx          # expect: 0 errors, no new warnings
dotnet run --project src/UserPortal.Web --launch-profile https
```

Open https://localhost:7180. Demo accounts: `user` / `User@123` (User type), `admin` / `Admin@123`.

## Scenarios

| # | Steps | Expected |
|---|-------|----------|
| 1 | Sign in as `user` | **My Goals** appears in the top menu |
| 2 | Open My Goals | Pastel board with three coloured columns, each count is 0, friendly empty messages |
| 3 | Click **Add goal** with every field empty | Messages next to Name and Expiry date; nothing saved |
| 4 | Enter a 101-character name / a past date | Name limited to 100 characters; past date rejected with a message |
| 5 | Create goals A (expires today), B (+2 days), C (+5 days) | Each appears at the **top** of New / In Progress with a success alert; A shows "Due today", B "Due in 2 days" (amber), C no highlight |
| 6 | Reload the page | Same goals, same order |
| 7 | Drag C above A | C is semi-transparent while dragging, a marker shows where it will land, the new order is kept after reload |
| 8 | Using only the keyboard (Tab, Enter, Space), do Move down, Move up, Edit and save, Mark complete, Reopen, Delete, and the delete confirmation | Every action works without a mouse and focus stays visible (SC-005) |
| 9 | **Edit** B, change the expiry to +10 days | B keeps its position; the Due soon highlight disappears |
| 10 | Drag A onto **Completed** | A moves to Completed with "Completed {today}"; success alert with **no** Undo button |
| 10a | Reload, then select **Reopen** on A | A is at the **top** of New / In Progress with the same name, description and expiry; "'A' was reopened."; no Edit on completed cards |
| 10b | Complete A again, then drag it from Completed onto New / In Progress | While dragging, only New / In Progress is highlighted (no Delete area); A is reopened at the top |
| 10c | Complete an overdue goal (see scenario 13) with **Mark complete**, then **Reopen** | It returns to the **Overdue** column |
| 11 | Drag B onto the **Overdue** column | Not allowed; nothing changes |
| 12 | Drag C onto the **Delete area**, then **Cancel** | C stays. Repeat and choose **Delete**: C is removed with a success alert |
| 13 | Make a goal overdue: in DevTools → Application → Local Storage, edit `userportal.goals.<id>` and set one Active goal's `ExpiryDate` to yesterday, then reload | The goal is in **Overdue** with a red border, an "Overdue by 1 day" badge, and the alert "You have 1 overdue goal." |
| 14 | Try to drag the overdue goal | It cannot be picked up; no Edit button. **Mark complete** moves it to Completed |
| 15 | Try to drag a Completed goal | It cannot be picked up; only **Delete** is offered (with confirmation) |
| 16 | Set the storage value to `not json`, then reload | Empty board with an error alert; the rest of the app still works |
| 17 | Sign out, sign in as `admin` | No My Goals link; going to `/goals` shows "My Goals is for User accounts." |
| 18 | Create a second User account as admin, sign in with it | Its board is empty; the first user's goals are not visible |
| 19 | Switch the OS to dark mode | Muted dark versions of the column colours; all text readable |
| 20 | Check contrast in DevTools (Inspect → colour picker contrast) on the column text, badges and the due soon label | Every pair is at least 4.5:1 (SC-008) |
| 21 | Narrow the window below 720px | Columns stack; all buttons still work |
| 22 | Repeat step 7 in Firefox | Drag and drop works |
| 23 | In DevTools, set `userportal.goals.<id>` to a JSON array of 100 Active goals with future dates (copy one goal object and change `Id`, `Name` and `SortOrder`), then reload, drag, reorder and complete a few | The page opens and every change appears with no visible delay (SC-004) |
| 24 | Start a change and, while it is saving, try to drag another card | The drag doesn't start and nothing changes twice |

## Account safety checks (Principle IV manual gate)

- `user` and `admin` can still sign in. Choosing the wrong account type on the sign-in page
  still fails.
- The Users admin page still works, and the existing `userportal.users` data still loads after
  the feature is added (sign in with accounts created before the change).
