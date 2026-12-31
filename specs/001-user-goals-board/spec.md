# Feature Specification: Personal Goals Board

**Feature Branch**: `001-user-goals-board`

**Created**: 2026-12-31

**Status**: Draft

**Input**: User description: "This application used for one of feature for User Type as user can login to system and they will get a new menu for creating goals for them self only. User can first create a goal with fields such as Name, Description and Expiry date. Below that user will get 3 columns for goals. 1. New/In Progress goal, 2. Completed Goals and 3 Overdue Goal. Goals which are about to complete in next 2 days, Should be high lighted. Goals which are already overdue should be shown as highest attention needed. Along with this display user can drag and drop goals from one section to another section. Overdue goals should not bel draggable. It only either completed or deleted. Only new goals should be moved to another 2 section like complete or delete. Keep drag and drop feature smooth with some of opacity. Oder of new or in progress goal order also changeable. And it should be preserved into local storage. Use very nice colours for task display board with light pestle suitable background."

**Feature classification**: This is a **User Types feature** under the constitution (Principle IV):
it adds a page and menu that only accounts of the **User** type can use. No automated tests or
coverage checks are required. The affected sign-in and access rules are checked by hand.

## Clarifications

### Session 2026-12-31

- Q: After a goal is created, should the user be able to edit its name, description or expiry
  date? → A: Yes, but only for goals in New / In Progress; completed and overdue goals cannot be
  edited.
- Q: Should Admin accounts also get their own personal goals board, or is My Goals only for
  accounts of the User type? → A: User accounts only; Admins don't see My Goals and cannot view
  any user's goals.
- Q: Which goals should be highlighted as "about to complete in the next 2 days"? → A: Goals in
  New / In Progress that expire today, tomorrow or the day after tomorrow (0–2 days left).
- Q: When a goal is dragged onto Completed, should it complete immediately, ask for confirmation
  first, or complete immediately but offer an Undo? → A: Complete immediately; the success alert
  offers Undo for 10 seconds or until the next action, returning the goal to where it was.
  *(Superseded on 2026-12-31 by the Reopen clarification below.)*
- Q: Can a completed goal be moved back to New / In Progress at any time? (bug
  `completed-goal-undo`) → A: Yes. Completed goals can be **reopened** at any time with a
  **Reopen** button or by dragging them back to New / In Progress. A reopened goal goes to the
  **top** of New / In Progress (or to Overdue if its expiry date has passed). Only its status
  changes: name, description and expiry date cannot be changed while it is completed. The
  10-second Undo in the success alert is removed.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Create a personal goal and see it on the board (Priority: P1)

A signed-in user of the **User** account type opens a new **My Goals** menu item. At the top of
the page is a form with Name, Description and Expiry date. After the user fills it in and saves,
the goal appears in the **New / In Progress** column below the form. The board shows three
columns side by side: **New / In Progress**, **Completed** and **Overdue**, each with a count of
its goals. The board sits on a light pastel background, and each column has its own soft
pastel colour so the three sections are easy to tell apart. Only the signed-in user's own goals
are shown.

**Why this priority**: Creating and seeing goals is the core value; without it nothing else
in the feature works.

**Independent Test**: Sign in as a User account, open My Goals, create a goal, and confirm
it appears in New / In Progress and is still there after reloading the page.

**Acceptance Scenarios**:

1. **Given** a signed-in User account, **When** they look at the navigation menu, **Then** they
   see a **My Goals** item, and selecting it opens the goals page.
2. **Given** the goals page, **When** the user enters a valid name and an expiry date of today
   or later and saves, **Then** the goal appears at the top of New / In Progress, a success alert
   says the goal was created, and the form is cleared.
3. **Given** the form, **When** the user tries to save with an empty name, a missing expiry
   date, or an expiry date in the past, **Then** the goal is not saved and a clear message is
   shown next to each invalid field.
4. **Given** two different User accounts with their own goals, **When** either one opens My
   Goals, **Then** they see only their own goals.
5. **Given** a signed-in Admin account, **When** they look at the navigation menu, **Then** My
   Goals is not shown, and going to the goals page address directly does not show any goals
   (they are told the page is for User accounts).
6. **Given** a user with saved goals, **When** they reload the page or sign out and back in,
   **Then** all their goals are shown in the same columns and order as before.
7. **Given** the goals page in light mode, **When** it is shown, **Then** the board has a light
   pastel background and each column has its own distinct soft colour (cool for New / In
   Progress, green for Completed, warm rose for Overdue), with all text easy to read.
8. **Given** a goal in New / In Progress, **When** the user selects **Edit**, changes the name,
   description or expiry date and saves, **Then** the card shows the new details in the same
   position, its Due soon highlight is updated, and a success alert confirms the change.
   Cancelling the edit leaves the goal unchanged.
9. **Given** a goal in Completed or Overdue, **When** the user views it, **Then** no Edit option
   is offered. (A completed goal can be reopened, which changes only its status; see User Story 3.)

---

### User Story 2 - Spot goals that are due soon or overdue (Priority: P1)

Goals whose expiry date is close are highlighted so the user notices them. Goals whose expiry
date has passed without being completed move automatically to the **Overdue** column and are
shown with the strongest warning on the page.

**Why this priority**: The main reason to track goals with an expiry date is to avoid missing
them; highlighting makes the board useful at a glance.

**Independent Test**: Create goals with expiry dates of today, in 2 days, in 5 days, and (by
changing the device date or using stored data) one in the past; confirm the first two are
highlighted as due soon, the third is not, and the past one is in Overdue with the strongest
warning.

**Acceptance Scenarios**:

1. **Given** a goal in New / In Progress whose expiry date is today, tomorrow or the day after
   tomorrow, **When** the board is shown, **Then** the goal is highlighted as **Due soon** with
   both a colour and a text label showing how many days are left.
2. **Given** a goal in New / In Progress whose expiry date is 3 or more days away, **When** the
   board is shown, **Then** it is shown normally with no highlight.
3. **Given** a goal that is not completed and whose expiry date is before today, **When** the
   board is shown, **Then** the goal is in the Overdue column, marked **Overdue** with the
   strongest warning style on the page and the number of days it is overdue.
4. **Given** the user has one or more overdue goals, **When** the page opens, **Then** an alert
   at the top of the board says how many goals are overdue.

---

### User Story 3 - Complete or delete goals by dragging and with buttons (Priority: P2)

The user drags a goal from New / In Progress and drops it on Completed to mark it done, or drops
it on a **Delete** area to remove it. While dragging, the card becomes semi-transparent and the
place where it can be dropped is highlighted, so the movement feels smooth. Overdue goals cannot
be dragged; instead each overdue goal has **Mark complete** and **Delete** buttons. Every goal
action is also available with buttons so the board works without a mouse.

**Why this priority**: It is the main way the user finishes or clears goals, but the board is
still useful (create and view) without it.

**Independent Test**: Drag a goal from New / In Progress to Completed and confirm it moves and
stays there after reload; try to drag an overdue goal and confirm it does not move; use the
overdue goal's Mark complete button and confirm it moves to Completed.

**Acceptance Scenarios**:

1. **Given** a goal in New / In Progress, **When** the user starts dragging it, **Then** the
   card becomes semi-transparent and the Completed column and the Delete area are highlighted as
   valid drop targets.
2. **Given** a goal being dragged from New / In Progress, **When** it is dropped on Completed,
   **Then** it moves to Completed, records the date it was completed, and a success alert
   confirms it. The alert has no Undo button.
2a. **Given** a goal in Completed, **When** the user selects its **Reopen** button or drags it
   onto New / In Progress, **Then** the goal becomes active again, its completion date is
   cleared, it appears at the **top** of New / In Progress (or in Overdue if its expiry date has
   passed), its name, description and expiry date are unchanged, and a success alert says
   "'{name}' was reopened." This works at any time, including after a reload.
3. **Given** a goal being dragged from New / In Progress, **When** it is dropped on the Delete
   area, **Then** the user is asked to confirm, and only after confirming is the goal removed,
   with a success alert.
4. **Given** a goal being dragged, **When** it is dropped on the Overdue column or outside any
   drop target, **Then** nothing changes and the card returns to where it was.
5. **Given** a goal in Overdue, **When** the user tries to drag it, **Then** it cannot be picked
   up; its **Mark complete** button moves it to Completed and its **Delete** button removes it
   after confirmation.
6. **Given** a goal in Completed, **When** the user drags it, **Then** only New / In Progress is
   highlighted as a valid drop target; dropping it there reopens it (scenario 2a) and dropping it
   anywhere else changes nothing. Its **Delete** button removes it after confirmation.
7. **Given** a goal in New / In Progress, **When** the user uses its **Mark complete** or
   **Delete** button instead of dragging, **Then** the result is the same as dragging.

---

### User Story 4 - Reorder goals in New / In Progress (Priority: P3)

The user drags goals up and down inside the New / In Progress column to put them in their own
priority order. The order is saved and kept the next time they open the page.

**Why this priority**: Helpful for personal prioritisation, but the board works without it.

**Independent Test**: Create three goals, drag the bottom one to the top, reload the page and
confirm the new order is kept.

**Acceptance Scenarios**:

1. **Given** at least two goals in New / In Progress, **When** the user drags one to a new
   position in the same column, **Then** a marker shows where it will land, and on drop the goal
   takes that position.
2. **Given** a reordered column, **When** the page is reloaded or the user signs in again,
   **Then** the goals are shown in the saved order.
3. **Given** a goal in New / In Progress, **When** the user uses its **Move up** or **Move
   down** button, **Then** it moves one place and the new order is saved.
4. **Given** a goal in the middle of the order becomes overdue, **When** the board is shown,
   **Then** it leaves New / In Progress and the remaining goals keep their relative order.

---

### Edge Cases

- **Empty columns**: each empty column shows a short friendly message (for example "No completed
  goals yet") instead of a blank area.
- **Expiry date is today**: the goal is not overdue yet; it is in New / In Progress and shown as
  Due soon with "Due today". It becomes overdue from the next day.
- **Page left open past midnight**: a goal that becomes overdue moves to Overdue the next time
  the board is refreshed (on page open or after any goal action).
- **Very long name or description**: limits are enforced in the form, and long text wraps on the
  card without breaking the layout.
- **Name with only spaces**: treated as empty and rejected.
- **Duplicate names**: allowed; goals are separate even if their names match.
- **Cancel delete**: if the user cancels the delete confirmation, the goal stays where it was.
- **Reopen an expired goal**: if a completed goal's expiry date has already passed, reopening it
  puts it in Overdue, where it can be completed again or deleted.
- **Missing or damaged saved data**: if saved goals cannot be read, the page still opens with an
  empty board and an error alert, and other parts of the app keep working.
- **Account deactivated or deleted**: the user can no longer sign in, so their goals are not
  shown to anyone.
- **Small screens**: the three columns stack vertically and all actions stay available through
  the buttons.

## Requirements *(mandatory)*

### Functional Requirements

**Access**

- **FR-001**: The system MUST show a **My Goals** navigation item only to signed-in accounts of
  the **User** type.
- **FR-002**: The goals page MUST only be usable by signed-in User accounts. Visitors who are not
  signed in MUST be sent to the sign-in page; Admin accounts MUST see a message that the page is
  for User accounts and no goals.
- **FR-003**: Users MUST only see, change and delete their own goals. No other account,
  including admins, can see a user's goals through the app.

**Create**

- **FR-004**: Users MUST be able to create a goal with a **Name** (required, 1–100 characters
  after trimming spaces), a **Description** (optional, up to 500 characters) and an **Expiry
  date** (required, a calendar date of today or later).
- **FR-005**: The form MUST check every field before saving, show a clear message next to each
  invalid field, and not save while any field is invalid. The same rules MUST also be checked
  when the goal is saved, not only in the form.
- **FR-006**: A new goal MUST be added at the top of New / In Progress, and the user MUST see a
  success alert and an empty form afterwards.
- **FR-006a**: Users MUST be able to edit the name, description and expiry date of a goal in
  New / In Progress, using the same rules as FR-004 and FR-005 (the new expiry date must be
  today or later). An edited goal keeps its place in the order. Goals in Completed or Overdue
  MUST NOT be editable.

**Board and status**

- **FR-007**: The page MUST show three columns below the form: **New / In Progress**,
  **Completed** and **Overdue**, each showing how many goals it holds.
- **FR-008**: Each goal card MUST show its name, description (if any) and expiry date, and, for
  completed goals, the date it was completed.
- **FR-009**: A goal that is not completed and whose expiry date is before today MUST be shown
  in Overdue, not in New / In Progress. This MUST be worked out again each time the board is
  shown or a goal changes.
- **FR-010**: Goals in New / In Progress with 0, 1 or 2 days left before their expiry date MUST
  be highlighted as **Due soon** with a colour and a text label ("Due today", "Due tomorrow",
  "Due in 2 days").
- **FR-011**: Overdue goals MUST use the strongest warning style on the page with an
  **Overdue** label and the number of days overdue, and the board MUST show an alert with the
  count of overdue goals when there is at least one.
- **FR-012**: Highlights and labels MUST not rely on colour alone and MUST be readable in both
  light and dark mode.
- **FR-012a**: The board MUST use a soft, pleasant colour scheme:
  - a light pastel background behind the whole board;
  - a distinct soft pastel colour for each column: a cool tone (such as soft blue or lavender)
    for New / In Progress, a soft mint green for Completed, and a soft rose or peach for Overdue;
  - goal cards in a lighter or white tone on top of their column's colour, with a gentle shadow
    so they stand out;
  - a warm amber tint for **Due soon** goals, and a stronger coral or red accent (for example a
    bold border and badge) for **Overdue** goals, so overdue goals stay the most noticeable
    item even among pastel colours.
- **FR-012b**: All text on the board MUST stay easy to read against its background, meeting the
  standard contrast level for normal text (at least 4.5 to 1). In dark mode the same colour
  roles MUST be used as muted, darker versions of the pastels, not the light pastels.
- **FR-013**: Completed goals MUST be listed with the most recently completed first; overdue
  goals MUST be listed with the most overdue first.

**Moving goals**

- **FR-014**: Users MUST be able to drag a goal from New / In Progress and drop it on
  **Completed** (marks it complete) or on a **Delete** area (removes it after confirmation).
- **FR-015**: While a goal is dragged, the card MUST appear semi-transparent and valid drop
  targets MUST be visibly highlighted; dropping on an invalid target MUST leave the goal
  unchanged.
- **FR-016**: Goals in Overdue MUST NOT be draggable and MUST offer **Mark complete** and
  **Delete** buttons. Goals in Completed MUST offer **Reopen** and **Delete** buttons, and can be
  dragged only onto New / In Progress (FR-017a).
- **FR-017**: No goal can be moved into Overdue by the user; it only gets there when its expiry
  date passes. Completed goals go back to New / In Progress only by being reopened (FR-017a).
- **FR-017a**: Users MUST be able to reopen any of their completed goals at any time, with the
  **Reopen** button or by dragging it onto New / In Progress. Reopening MUST make the goal active,
  clear its completion date and put it at the **top** of New / In Progress (or in Overdue if its
  expiry date has passed). Reopening MUST NOT change the goal's name, description or expiry date.
  The success alert after completing a goal MUST NOT offer Undo.
- **FR-018**: Every drag action MUST also be available through buttons (Mark complete, Reopen,
  Delete, Move up, Move down) usable with the keyboard. Goals in New / In Progress also have an **Edit**
  button (FR-006a).
- **FR-019**: Every delete MUST ask for confirmation that names the goal, and cancelling MUST
  leave it unchanged.
- **FR-020**: Every successful change (create, edit, complete, reopen, delete, reorder) MUST show a short
  success alert, and every failure MUST show a plain-language error alert. Action buttons MUST
  be disabled while a change is being saved.

**Order and saving**

- **FR-021**: Users MUST be able to change the order of goals in New / In Progress by dragging
  within the column or with Move up / Move down.
- **FR-022**: All goals, their status, completion dates and the New / In Progress order MUST be
  saved in the browser and restored when the user returns, signs in again or reloads.
- **FR-023**: Adding goals MUST NOT change or break existing saved users or sessions.

### Key Entities

- **Goal**: A personal target owned by one user. Has a name, an optional description, an expiry
  date, a status (active or completed), the date it was created, the date it was completed (when
  completed), and its position in the New / In Progress order. "Overdue" is not stored; it is
  worked out from an active goal's expiry date and today's date.
- **User (existing)**: The account that owns goals. Only accounts of the User type have goals.
  Each goal belongs to exactly one user.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: A user can create a goal in under 30 seconds from opening My Goals.
- **SC-002**: 100% of goals with 0–2 days left are highlighted as Due soon, and 100% of
  uncompleted goals past their expiry date appear in Overdue, when checked by hand against a set
  of goals with known dates.
- **SC-003**: After a reload, 100% of goals are shown in the same column and, for New / In
  Progress, the same order as before.
- **SC-004**: Dragging a goal gives visible feedback (transparent card and highlighted target)
  immediately, and the goal is in its new place as soon as it is dropped, with no visible delay
  for a board of up to 100 goals.
- **SC-005**: Every board action (complete, reopen, delete, reorder) can be done using only the keyboard.
- **SC-006**: Overdue goals can never be dragged, completed goals can only be dropped on New /
  In Progress, and no invalid drop ever
  changes a goal, in every case checked by hand.
- **SC-007**: A first-time user can tell which goals need attention (due soon or overdue) within
  5 seconds of opening the page.
- **SC-008**: 100% of text and labels on the board meet the 4.5 to 1 contrast level in both
  light and dark mode, and each of the three columns can be told apart by colour at a glance.

## Assumptions

- **User type only**: The feature is for accounts of the existing **User** type; Admin accounts
  do not get My Goals. Admins cannot see or manage other users' goals.
- **"Next 2 days"** means the expiry date is today, tomorrow or the day after tomorrow (0–2 days
  left), using the user's local calendar date.
- **Expiry date only**: the expiry is a date without a time; a goal is overdue from the day after
  its expiry date.
- **Single "New / In Progress" status**: new and in-progress goals are the same status and share
  one column; there is no separate "started" step.
- **Delete is permanent**: deleted goals cannot be restored.
- **Colours**: the exact shades are chosen during design within the colour roles in FR-012a; the
  pastel look applies to the goals board only, and the rest of the app keeps its current style.
- **Out of scope**: editing the details of completed or overdue goals (completed goals can only
  change status, by being reopened), changing the
  order of Completed or Overdue, reminders or notifications, sharing goals, and admin reporting.
- **Storage**: goals are saved in the same browser as the rest of the app, so they are not
  shared across devices or browsers, and clearing browser data removes them.
- **Cleanup**: goals of deleted accounts are not removed automatically; they are simply never
  shown.
- **Testing**: as a User Types feature, no automated tests are written (constitution
  Principle IV); acceptance scenarios and the sign-in and access rules are checked by hand.
