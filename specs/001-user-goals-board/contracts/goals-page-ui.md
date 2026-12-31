# Contract: My Goals page (UI)

What the user sees and can do. `data-test` names keep the page easy to check by hand and leave
room for automated checks later. Behaviour rules are in [spec.md](../spec.md).

## Route and navigation

| Item | Contract |
|------|----------|
| Route | `/goals` (`Pages/Goals.razor`), uses `MainLayout` |
| Nav link | `MainLayout.razor`: `<NavLink href="goals" data-test="nav-goals">My Goals</NavLink>`, shown only when `CurrentUser.Role == UserRole.User` |
| Not signed in | `MainLayout` redirects to `login` (existing behaviour) |
| Admin account | Card `data-test="goals-access-denied"`: "My Goals is for User accounts." with a link to the dashboard; no goals loaded |
| Page title | `My Goals · User Portal` |

## Page layout (top to bottom)

1. **Header**: "My Goals" plus the hint "Goals are private to you and saved in this browser."
2. **Alerts** (`data-test="goal-message"`): success (`alert alert-success`, `role="status"`) or error
   (`alert alert-error`, `role="alert"`) with a dismiss button. After a goal is completed, the
   success alert says "'{name}' was marked complete." (no Undo button). Reopening shows
   "'{name}' was reopened.". Overdue summary
   (`data-test="overdue-alert"`): "You have N overdue goal(s). Mark it/them complete or delete it/them below." Shown when N ≥ 1.
3. **Delete confirm bar** (`data-test="delete-confirm"`): "Delete '<name>'? This can't be undone."
   with `data-test="confirm-delete"` (danger) and `data-test="cancel-delete"`.
4. **Create / edit form** (`data-test="goal-form"`):

| Field | Element | data-test | Notes |
|-------|---------|-----------|-------|
| Name | `<input maxlength="100">` | `goal-name` | Required |
| Description | `<textarea maxlength="500">` | `goal-description` | Optional, with a character counter. Uses the shared `input, select, textarea` styles in `app.css` |
| Expiry date | `<input type="date" min="{today}">` | `goal-expiry` | Required |
| Save | button | `goal-save` | "Add goal", or "Save changes" when editing; disabled while busy |
| Cancel edit | button | `goal-cancel-edit` | Only shown when editing |

   Each invalid field shows `<span class="field-error" data-test="error-{field}">` and gets
   `aria-invalid="true"` and `aria-describedby`.

5. **Board** (`.goals-board`): three columns, stacked on screens narrower than 720px.

| Column | data-test | Count badge | Empty text |
|--------|-----------|-------------|------------|
| New / In Progress | `col-inprogress` | `count-inprogress` | "No goals in progress. Add one above." |
| Completed | `col-completed` | `count-completed` | "No completed goals yet." |
| Overdue | `col-overdue` | `count-overdue` | "Nothing overdue. Nice work!" |

   A **Delete area** (`data-test="drop-delete"`, "Drop here to delete") is shown while a drag
   is in progress.

## Goal card (`data-test="goal-{id}"`)

Shows the name, description, "Expires {date}", an urgency badge (`Due today` / `Due tomorrow` /
`Due in 2 days` / `Overdue by N days`) and, for completed goals, "Completed {date}".

| Column | Draggable | Buttons (data-test) |
|--------|-----------|---------------------|
| New / In Progress | yes | `move-up`, `move-down`, `edit`, `complete`, `delete` |
| Overdue | no | `complete`, `delete` |
| Completed | yes, onto New / In Progress only | `reopen`, `delete` |

Buttons have text or an `aria-label` that names the goal (e.g. "Move 'Read book' up").
Move up is disabled on the first card and Move down on the last. All buttons are disabled while
a change is being saved.

## Keyboard focus

| After | Focus moves to |
|-------|----------------|
| Edit | The Name field |
| Delete (button or drop) | The Cancel button in the confirm bar |
| Confirm delete | The card now in the deleted card's place (or the one above it); the column heading (`tabindex="-1"`) if the column is empty |
| Mark complete (button or drop) | The completed card (now in Completed) |
| Reopen (button or drop) | The reopened card (top of New / In Progress, or in Overdue) |
| Move up / Move down | The same button on the moved card, or the other move button when it reaches the top or bottom |

Cards have `tabindex="-1"` and are named by their `aria-label` (the goal name), so a screen
reader announces which goal now has focus. They are not in the Tab order themselves; pressing
Tab moves to the card's first button. Cards and headings show a focus ring only for keyboard
focus (`:focus-visible`).

## Drag and drop

| Drag from | Drop on | Result |
|-----------|---------|--------|
| New / In Progress card | Completed column | `CompleteAsync`, success alert |
| New / In Progress card | Delete area | Delete confirm bar |
| New / In Progress card | Another New / In Progress card | `MoveAsync` to that card's position |
| New / In Progress card | New / In Progress empty space | `MoveAsync` to the end |
| New / In Progress card | Overdue column / anywhere else | Not allowed; nothing changes |
| Completed card | Anywhere in the New / In Progress column | `ReopenAsync`; the goal goes to the top |
| Completed card | Completed / Overdue column, Delete area, anywhere else | Not allowed; nothing changes (the Delete area is not shown for completed cards) |
| Overdue card | — | Cannot start a drag |
| Any card while a change is saving | — | Cannot start a drag; drops are ignored (research R11) |

Visual states (CSS classes): `.is-dragging` (dragged card, opacity .45), `.is-drop-target`
(valid zones while dragging), `.is-drag-over` (zone under the pointer), `.drop-before`
(reorder marker). See research R2 and R9.
