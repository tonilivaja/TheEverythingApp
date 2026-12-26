# Implemented Features

**Error responses of all endpoints:** `400` with validation problem details (`errors`) when a request breaks a field limit, `400` or `409` with `{ message }` when it breaks a rule of the app (`RuleViolationException`), `404` for an unknown id or `/api` path, `401` without a valid `jwt` cookie. Any other error is `500` with `{ message }` ("Something went wrong on the server. ..."); the exception is logged by the API and not sent. Added 2026-12-23.

## Auth (`/api/auth`)

Single-user authentication. No refresh tokens: a session lasts 60 days (`Jwt:ExpiryMinutes` 86400 and the cookie's 60 days, since 2026-12-22; before, 24 hours).

**Entities:**
- `User` — `Id`, `Username`, `PasswordHash`, `CreatedAt`

**Endpoints:**
| Method | Route | Auth | Description |
|---|---|---|---|
| POST | `/api/auth/register` | No | Create account (username min 3, max 15; password min 6) |
| POST | `/api/auth/login` | No | Sets the `jwt` httpOnly cookie; body is `{ username }`. `401` with `{ message }` on bad credentials |
| GET | `/api/auth/me` | Yes | Current user as `{ id, username }`. `401` if the cookie is missing/invalid or the user no longer exists |
| POST | `/api/auth/logout` | Yes | Deletes the `jwt` cookie, returns `204` |
| POST | `/api/auth/change-password` | Yes | `ChangePasswordRequest(CurrentPassword, NewPassword)`, new password min 6. `204`; `400` with `{ message }` when the current password is wrong. Tokens issued before stay valid until they expire |

**DTOs:**
- `RegisterRequest`, `LoginRequest` — username + password
- `ChangePasswordRequest(CurrentPassword, NewPassword)`
- `LoginResult(UserId, Username)` — internal, service → controller; input to `IJwtService.GenerateToken`. It is in `Application`, not in `Contracts`, because it is never sent over HTTP
- `AuthResponse(Username)` — register response
- `UserResponse(Id, Username)` — `/me` response

**Notes:**
- Passwords hashed with BCrypt
- Username uniqueness enforced in code + DB unique index; a duplicate returns `409`
- Register does not sign the user in — it sets no cookie. A client has to log in after registering
- The token is never returned in a response body

---

## Frontend

`TheEverythingApp.Web`, served by the API at `/`. Every implemented feature has its pages; the Scalar UI is not needed for daily use.

- **Formats** (`Program.cs`): a fixed culture, the same on every device whatever the browser language: English texts, dates as `22.12.2026.` (`dd.MM.yyyy.`, also in the date pickers), Monday as the first day of the week, numbers as `2,300.5`. `HabitText.Date` shows `Tue 22.12.2026.`
- **Page header** (`Common/PageHeader.razor`): every page starts with it: an optional back link, the title, an optional subtitle, and the page's buttons on the right
- **Theme** (`Layout/AppTheme.cs`, `wwwroot/css/app.css`, decided 2026-12-22): neutral grays (the Tailwind "zinc" scale), a near-black primary color (white in dark mode) for filled buttons and the logo, green and red only for status, blue for today. White page, light-gray sidebar, cards with a 1 px border and a faint shadow, 6 px corners, the device's system font at 14 px, buttons without capital letters. Light or dark follows the device setting (`MudThemeProvider` with `GetSystemDarkModeAsync` on first render and `ObserveSystemDarkModeChange`), including the loading screen
- **Top bar** (only when signed in; the sign-in and register pages show the logo above their card): a button that shows or hides the sidebar, breadcrumbs for the current page ("Habits / Month view", set in `MainLayout.Breadcrumbs` from the address), and today's date (hidden on phones)
- **Sidebar** (`MudDrawer`, only when signed in): the logo (`Layout/AppLogo.razor`) and "Everything" at the top; Dashboard under "Overview", Month view, Year view and Habits under "Habits", Workouts and Workout types under "Training", Body log and Measures under "Body", To-do and Archived under "Tasks", Birthdays under "People", Settings under "Account"; at the bottom the user's initial and name with a sign-out button. `DrawerVariant.Responsive` with `DrawerClipMode.Never`: full window height next to the top bar on wide screens, an overlay on narrow screens
- `/` (`Pages/Home.razor`, "Dashboard"): loads the active habits, `GET /api/habits/stats`, the entries of the current week, `GET /api/todos` and `GET /api/birthdays` in parallel. The habits, the to-dos and the birthdays load and fail independently
  - At the top, `BirthdayNotice` (`Web/Features/Birthdays/`): the birthdays today and in the next 3 days (`BirthdayText.NoticeDays`), earliest first, each with "Today" or "Tomorrow, Fri 25.12.2026." and "turns 30" when the year is known, and a link to `/birthdays`. Green when the first one is today, blue otherwise; nothing is shown when there are none. A failed load shows a one-line error
  - Four numbers: logged today (habits with an entry today, done or not done, of all active habits), on track this week (green week summaries of the habits with a goal; the note counts the red ones), the average `GoalRateLast7Days`, and the best `CurrentWeekStreak` with the habit's name
  - "This week": a table with one row per habit and one column per day (Monday to Sunday, today highlighted): ✓, ✗, the amount, or "–" for a past day without an entry, green or red as in the month view; the last column is the week summary from `MonthGrid.Summarize` as a status label. Rows follow the habit order. A day up to today can be tapped, with the same behavior as in the month view (`HabitActions.EditDayAsync`); after a change the whole page loads again, so the numbers update. A dot marks an entry with notes
  - "To-do": four numbers about the open to-dos, each a link to `/todos`, shown when there is at least one open to-do: Overdue (red when not 0; the note gives the oldest deadline), Due today (amber when not 0; the note counts the high-priority ones), Next 7 days (tomorrow to a week from today, the same as the group on the To-do page; the note gives the next deadline), and High priority of all open to-dos (the note counts the open to-dos without a deadline). Counted in `Home.razor` (`Count`) from the same `GET /api/todos` call
  - Below the numbers, the reminders: open to-dos that are overdue or due within 3 days (`ReminderDays` in `Home.razor`), earliest deadline first, then high priority first. The check box completes a to-do, a tap on the title opens `TodoDialog`. A line below the list counts the other open to-dos and links to `/todos`. Shown also when there are no habits
- `/login`: username and password. Bad credentials show "Invalid username or password." Any other failure shows the HTTP status code
- `/register`: username (3 to 15 characters), password (at least 6), and confirm password. After registering, the app logs in automatically. `409` shows "The username '...' is already taken."
- A "Not found" page for any route that does not exist
- **Session**: on start, the app calls `GET /api/auth/me` once. Every page except login, register and not found requires a signed-in user; opening one without a session redirects to `/login?returnUrl=...`, and after login the app returns to that page. Opening `/login` or `/register` while signed in goes to the return page or `/`
- **Sign out**: calls `POST /api/auth/logout` and goes to `/login`
- **Expired session**: when any API call outside `api/auth/` returns `401`, the app marks the user as signed out and redirects to `/login`
- Installable as a PWA (manifest, icons, a service worker that caches the app files in the published build)

Implementation: `CookieAuthenticationStateProvider` and `SessionExpiredHandler` in `Web/Features/Auth/`; see [architecture.md](./architecture.md#frontend-authentication).

### Settings page

`/settings` (`Web/Features/Settings/SettingsPage.razor`), in the sidebar under "Account". Calls go through `SettingsClient`. Three sections, each a card with a description on the left and the controls on the right (stacked on phones):

- **Password**: current password, new password (at least 6), confirmation; `POST /api/auth/change-password`. A wrong current password shows the API's message
- **Export**: a period (`DateRangeSelect`: All dates, This week, Last week, This month, Last month, This year, Last year, Custom with From and To; it applies to habit entries and workouts, the file always has all workout types and to-dos) and a Download button. The button is a link to `GET /api/data/export?from=&to=` with the `download` attribute, so the browser saves the file and the Blazor router does not handle the link
- **Import**: choose a `.json` file (`MudFileUpload`, at most 20 MB). The page reads it in the browser and shows the file name, export date, number of habits and entries, their first and last date, the number of to-dos, workouts and workout types; a file that is not a `DataExport` or has another `FormatVersion` shows an error. Then a period for the entries to import (the same presets, applied to the dates in the file), the number of entries and workouts in that period, "Replace entries that already exist on the same date, and to-dos and workouts that already exist", and Import (`POST /api/data/import`). The result shows the counts from `ImportResult`, and a warning for habits with another tracking type

### Habits pages

In `Web/Features/Habits/`. All API calls go through `HabitsClient`. "Today" is always the device's local date (`LocalDate.Today`), sent as `today` to the stats endpoints.

- `/habits/month` and `/habits/month/{year}/{month}` (`HabitsMonthPage`): the month view. The rules are in `MonthGrid.cs`; the decisions are in [roadmap.md](./roadmap.md#habits-month-view)
  - `/habits/month` shows the current month. A year outside 2000–2100 or a month outside 1–12 also shows it. A "Year view" button opens the year of the shown month
  - The page shows the days of the month only, 1 to 28, 29, 30 or 31 (changed 2026-12-22; before, a week belonged to the month of its Monday). Weeks run Monday to Sunday, so the first and the last week of a month can have fewer than 7 rows
  - A week that is split between two months has a summary row in both months, with the same result: the summary is always for the whole Monday to Sunday week, including the days of the other month (`MonthGrid.IsSplit`). Its row shows "Whole week 28.12. – 03.01." under the week number, and its tooltips say so. Entries are loaded from the Monday of the first week to the Sunday of the last week
  - Loads `GET /api/habits?includeInactive=true` and `GET /api/habits/entries` (Monday of the first week to Sunday of the last) in parallel. Columns: active habits, plus inactive habits that have entries in these weeks, in the habit order (`SortOrder`). Each header shows the name (a link to the details page) and the goal in short form ("≤ 2,200 kcal", "≥ 4/7")
  - One table for the whole month: one row per day and a summary row ("Week {ISO week number}") after each Sunday. The table scrolls in both directions inside its own box; the header row and the day column stay in place. Today's row is highlighted; when the page shows the current month it scrolls to today's row on load
  - Cells: ✓ for a done Binary entry (its labels instead for a habit with labels), ✗ for a not-done Binary entry, the amount for a Quantified entry, "–" for a past day without an entry (Binary) or without a value (Quantified).
  - Day colors (`MonthGrid.DayState`, decided 2026-12-23): the text of a cell is green when the day meets the goal and red when it does not (classes `good` and `bad`). Binary, also without a weekly goal: done is green for "at least" habits and red for "at most" habits, not done the opposite. Quantified: the value against the daily target (≥ for "at least", ≤ for "at most"); no color without a target. The dashboard uses the same rule for its ✓, ✗ and amounts An entry with notes has a small blue dot after its value (class `has-note`) and the notes as a tooltip; the details page lists them. Future days cannot be edited
  - Press and hold a cell for 500 ms (`PressTimer`, measured from `pointerdown` to `click`, because iPhone Safari sends no `contextmenu` for a long touch) or right-click it: `EditDayAsync` with `openDialog`, which opens `EntryDialog` also for a Binary habit without labels, so ✓ and ✗ days can get notes. The habit linked to workouts opens `WorkoutDialog` as on a tap. Day cells have `user-select: none` and `-webkit-touch-callout: none`. The same on the dashboard
  - Tapping a cell (`HabitActions.EditDayAsync`, shared with the dashboard): for the habit linked to workouts it opens `WorkoutDialog` for a new workout on that day. A Binary habit without labels changes at once: empty → done (`POST`) → not done (`PUT` with `IsDone = false`) → empty (`DELETE`). Any other habit opens `EntryDialog` for that day: a new entry starts with an empty amount (not the target), an existing entry is edited with `PUT .../entries/{entryId}` and can be deleted. After a change the page reloads the entries
  - Summary row (`MonthGrid.Summarize`; the result comes from `HabitWeek.Evaluate` in `Contracts`, which the API uses for the week streaks):
    - Binary: "N/7", N = done days. Each day is done, not done, or open (no entry). With a goal, the color is shown as soon as the open days cannot change it, also in the current week: "at least" is green when done ≥ goal and red when done + open < goal; "at most" is red when done > goal and green when done + open ≤ goal. Otherwise the current week is neutral and a finished week with open days shows "N missing", neutral. Without a goal: "N/7" without color, or "N missing" for a finished week with open days
    - Quantified, finished week: the average per day when all 7 days have a value, green or red against the target (exact average; the text is rounded to whole numbers from 100 up, else one decimal). With missing values: "N missing", neutral
    - Quantified, current week: the average so far, neutral
    - No goal: no color. Future weeks: empty
- `/habits/year` and `/habits/year/{year}` (`HabitsYearPage`, rules in `YearGrid.cs`; added 2026-12-22): one row per month, one column per habit (active habits, plus inactive habits with entries in the year), and a total row for the year. ‹ and › switch years, "This year" goes back. A tap on a month or a cell opens the month page. Entries are loaded in two calls (January to June, July to December), because the range is longer than the 366 days that `GET /api/habits/entries` allows
  - Binary with a weekly goal (also the habit linked to workouts): weeks on track out of the weeks of the month, "3/4", with the done days below ("17 days"). A week counts in the month of its Thursday (the ISO rule), so each week counts once in the year; weeks are judged with `HabitWeek.Evaluate` on all 7 days. A finished month is green when every week was on track, red when a week missed the goal, neutral when a week is not decided (days not filled in)
  - Binary without a goal: done days out of the days of the month (up to today), without a color
  - Quantified: the average per day of the month; a finished month is green or red against the target when every day has a value, otherwise "N missing"
  - The current month is neutral, future months are empty. Months and days before the habit started (the day it was created, or its first entry if earlier) are not counted
  - The total row: weeks on track of the year and the done days, the average of all values (Quantified), or the done days; without a color
- `/habits` (`HabitsPage`): loads `GET /api/habits` and `GET /api/habits/stats` in parallel and shows one list with a row per habit in the habit order, inactive habits last. On wide screens the list has a header row (Today, Habit, Week streak, 7 days, 30 days) and the stats are columns; on phones the stats are a row below the name, each with its label
  - A checkbox per habit for "done today" (`CompletedToday`). Checking a Binary habit without labels logs an entry for today at once; if today is marked not done, it changes that entry to done (a habit with labels opens the dialog for the entry, set to Done). A not-done day shows "Today: Not done". Checking a Quantified habit or a habit with labels opens the entry dialog with today's date fixed and the amount filled in with the target. Unchecking deletes today's entry (its id comes from `TodayEntry` in the stats). Inactive habits have the checkbox disabled
  - A row shows the name (a link to the details page), the goal and the description, today's amount, labels and notes, and the stats: `CurrentWeekStreak` with `LongestWeekStreak` below it ("–" for a habit without a goal), and `GoalRateLast7Days` and `GoalRateLast30Days`. A caption below the list explains the stats
  - A menu per habit: Log entry (any date up to today), Details and history, Edit, Delete. For the habit linked to workouts: Log workout and Workouts instead of Log entry
  - The habit linked to workouts (`LinkedToWorkouts`) has a "Workouts" badge. Its check box opens `WorkoutDialog` for today and is disabled once today has a workout
  - "Show inactive" switch (`includeInactive=true`), "Reorder", and buttons for the month view (hidden on phones; it is in the drawer) and "New habit"
  - Reorder: the menu of each row is replaced by ↑ and ↓ buttons (the button says "Done" to leave). A habit moves only among the active or among the inactive habits; the habit linked to workouts does not move and no habit moves above it. Each move sends all ids of the list to `PUT /api/habits/order`
- `/habits/{id}` (`HabitDetailsPage`): a back link to Habits, the name and description, buttons for Edit, Delete and Log entry; the type, goal, status and creation date; stat tiles (week streak, best week streak and weeks on track "8 of 12" only for a habit with a goal; days done or days with a value; goal met in the last 7 and 30 days) with a caption that explains them; the charts (`HabitCharts.razor`, see below); the entry history (newest first, with a Labels column for habits with labels) with optional From and To dates; buttons for Log entry, Edit and Delete. Each entry has Edit (opens `EntryDialog` with the entry, including its notes) and Delete (after a confirmation). For the habit linked to workouts: a Log workout button, the type "Filled in from the workouts", only the days with a workout in the history (a Workouts column with the type names, no delete buttons), and a caption that points to the Workouts page. A habit that does not exist shows "This habit does not exist."
  - Charts (`HabitCharts.razor`, added 2026-12-23): SVG drawn by the component, no chart package. A period choice of 4 weeks, 3 months (default) or 12 months, always whole weeks Monday to Sunday, the last one the current week; the component loads `GET /api/habits/{id}/entries` for the period itself and again when the page loads the habit again. Quantified: a line of the values per day (12 months: the average per week) with the target as a dashed line; points green or red by `MonthGrid.DayState` (weekly points by the week result); the line breaks at days without a value. Binary (also the habit linked to workouts): bars of the days done per week, colored by the week result, with the weekly goal as a dashed line. For a habit with a goal, a strip under the plot has one cell per week, green, red, or grey for an open week (`MonthGrid.Summarize`). A line below gives the average or the days done, the days that met the target, and the decided weeks on track. Tooltips on points, bars and week cells
- `HabitDialog`: create or edit. Name (2 to 25), description (up to 50), tracking type (only when creating; shown read-only when editing), for Quantified a daily goal (At least / At most, target value, unit up to 10), for Binary a weekly goal (At least / At most, 1 to 7 days, optional), "Filled in from workouts" (only when creating; it hides "Record labels"; a second linked habit shows the `409` message) and "Record labels", and Active (only when editing). It always sends all goal fields, because `PUT` replaces them
- `EntryDialog`: logs an entry, or edits one when `Entry` is set (then the date is fixed and there is a Delete button). Date (up to today), Done / Not done (only for Binary, a `MudToggleGroup`; `MarkAsDone` opens a not-done entry as done), amount (only for Quantified), labels (only for habits with labels when Done, with `LabelsInput`), notes (up to 500). A duplicate date (`409`) shows "There is already an entry for {date}. A habit has at most one entry per day.", with the date in the app's display format
- `LabelsInput`: selected labels as chips (click × to remove), a text field to add a new one (Enter or +), and the labels used before (`GET .../labels`) as chips to add with one click. At most 10 labels of up to 30 characters. The entry dialog has a disabled hidden submit button, so Enter in the label field does not submit the form
- Deleting a habit asks for confirmation and suggests setting it inactive instead, to keep the history
- Errors from the API are shown in the dialog that caused them, or as a snackbar

### To-do pages

In `Web/Features/Todos/`. All API calls go through `TodosClient`. "Today" is the device's local date (`LocalDate.Today`).

- `/todos` (`TodosPage`): the subtitle counts the open and the overdue to-dos; buttons for Archived and New to-do
  - Quick add: a title field (Enter adds the to-do), Priority and Deadline, and Add. Priority and deadline are kept for the next to-do, and the title field keeps the focus. The form has no validator (an empty field would show an error each time it loses focus); Add is disabled while the title is empty, and `MaxLength="200"` limits the field
  - Open to-dos in groups by deadline: Overdue, Today, Next 7 days, Later, No deadline (empty groups are not shown). In a group: high priority first, then the earliest deadline, then the oldest (`TodoActions.ByPriority`)
  - Completed to-dos below, the last completed first, with "Archive all completed" (`POST /api/todos/archive-completed`)
  - A row (`TodoRow`): a check box (complete or reopen), the title (a tap opens `TodoDialog`), the priority label (High red, Medium grey, Low a grey badge), for an open to-do the deadline as text ("Overdue by 2 days", "Due today", "Due in 3 days"; red when overdue, amber when due today) and the date, for a completed one the completion date, and the notes (up to three lines, line breaks kept; not shown for completed to-dos). A menu: Edit, Archive, Delete (after a confirmation)
- `/todos/archived` (`ArchivedTodosPage`): archived to-dos, the last archived first, with the archive date and the date they will be deleted (`ArchivedAt` + `TodoResponse.ArchivedDaysKept` days). A menu: Restore, Delete now
- `TodoDialog`: create or edit. Title (up to 200), Priority (default Medium), Deadline, Notes (up to 1000, the field grows with the text)
- Deadline (`Deadline.cs`): the user picks a period and the app stores the date. `DeadlinePreset`: No deadline, in 1, 2 or 3 days, end of this week, end of next week, end of this month, end of this quarter, end of this year. Weeks end on Sunday (on a Sunday, "end of this week" is today); quarters end on 31.3., 30.6., 30.9. and 31.12. Each option shows the resulting date. When editing a to-do that has a deadline, the first option is "Keep · {date}" (the select's value is `null`) and is selected; the helper text below the select shows the chosen deadline as text. There is no date picker

---

### Workouts pages

In `Web/Features/Workouts/`. All API calls go through `WorkoutsClient`. In the sidebar under "Training".

- `/workouts` (`WorkoutsPage`): buttons for Workout types and Log workout. A period (`DateRangeSelect`, default This year since 2026-12-22) and a workout type filter (all types, inactive included). Loads `GET /api/workouts/stats` and `GET /api/workouts` with the same filter in parallel
  - Four tiles: workouts, days with a workout, per week (workouts divided by the weeks from the start of the period, or the first workout for All dates, to its end or today, whichever is earlier; at least one week), total time (only workouts with a duration)
  - Three cards with bars relative to the largest count: by kind (all three), by workout type (with the total time), by muscle group (all twelve; zeros greyed). A caption says that a workout counts for every muscle group of its type, as the type is now
  - The log: date, type with its kind badge and muscle groups, duration, notes; a menu with Edit and Delete (after a confirmation). On phones duration and notes move under the type
- `/workouts/types` (`WorkoutTypesPage`): the types with kind, muscle groups and the number of workouts; "Show inactive"; a menu with Edit and Delete. Delete of a type with workouts shows a message that suggests setting it inactive (the API returns `409` as well). On phones kind and muscle groups move under the name
- `WorkoutDialog`: logs a workout (on `Date`, default today) or edits one. Date (up to today), workout type (active types, plus the type of the edited workout), "New type" (opens `WorkoutTypeDialog` and selects the new type), duration in minutes (optional, 1 to 1440), notes (optional, up to 500). With one type it is preselected
- `WorkoutTypeDialog`: name (2 to 40), kind, muscle groups as check boxes, Active (only when editing)

### Body log pages

In `Web/Features/Body/`. All API calls go through `BodyClient`; texts, colors and the target math are in `BodyText`. In the sidebar under "Body". Added 2026-12-23. Measurements are irregular (weekly or every few weeks), so everything is computed from the measurements themselves, not per day or week.

- `/body` (`BodyPage`): buttons for Measures and Log measurements. A period choice (3 months, 12 months (default), All). One card per active measure (`.body-grid`), a link to its page:
  - The name and the time since the last measurement ("yesterday", "3 weeks ago"; amber after `BodyText.StaleDays` = 30 days), the latest value with its unit
  - The change since the measurement before, green or red by the goal (`BodyText.ChangeClass`: for Decrease a decrease is green, for Increase an increase; no color without a goal or for ±0)
  - A compact `BodyChart` of the period, the change over the period (first to last measurement in it)
  - With a target: "Target 80 kg · 2.4 kg to go" (or "reached") and a bar from the first measurement ever to the target (`BodyText.Progress`), green when reached
  - Without measures: an empty state with New measure
- `/body/{id}` (`BodyMeasurePage`): back link, Edit and Log measurement (disabled for an inactive measure); facts (latest with the time since, target and distance, count since the first date, status); the same period choice; six tiles for the period (change, lowest, highest, average, count) and "Since first" (latest minus first of all); a full `BodyChart`; the history, newest first, with the change from the measurement before (colored), notes (under the date on phones), and a pencil that opens `MeasurementDialog`
- `/body/measures` (`BodyMeasuresPage`): the measures with unit, goal, target and the number of measurements; "Show inactive"; a menu with Edit and Delete. Delete asks first and names the number of measurements that go with it
- `BodyChart`: SVG like the habit charts (same CSS classes), with time on the x axis, so measurements weeks apart are drawn weeks apart. The y axis does not start at 0 (it spans the values and the target, in steps of 1, 2, 2.5 or 5 × 10ⁿ). Each point after the first is green or red by the change from the one before it; the target is a dashed line; tooltips on the points. Five x labels: "dd.MM." up to 183 days, "MMM yyyy" for longer. `Compact`: 56 px high, no labels, no grid
- `LogMeasurementsDialog`: a date (up to today) and one field per measure (all active measures on `/body`, one on a measure's page), each with the last value and its date below. Empty fields are not saved; one Notes field (up to 200) is saved with every value entered. A measure that already has a measurement on that date gets the new value
- `MeasurementDialog`: date, value and notes of one measurement; Delete
- `BodyMeasureDialog`: name (2 to 30), unit (up to 10, required), goal (No direction, Lower is better, Higher is better), target (only with a goal), Active (only when editing)

### Birthdays page

In `Web/Features/Birthdays/`. All API calls go through `BirthdaysClient`; the next date, the sorting and the texts are in `BirthdayText` (using `BirthdayCalendar` from `Contracts`). In the sidebar under "People". Added 2026-12-24.

- `/birthdays` (`BirthdaysPage`): New birthday; one table sorted by the next birthday (today first), then by name: the name with the notes below it, the birthday ("14 March 1990", or "14 March" without a year), the next one ("In 80 days" with the date and "turns 37"; "Today", "Tomorrow" or "In 3 days" as a label for the ones the dashboard shows, and those rows are highlighted), the current age ("–" without a year), and a menu with Edit and Delete (asks first). On phones the birthday column is shown under the name and the age column is hidden. Empty state without birthdays
- `BirthdayDialog`: name (2 to 50), day, month (a list of the month names), year (optional), notes (up to 500). Below the date, the next birthday with the date and the age, or the problem: a date that does not exist ("31 April does not exist."), 29 February of a year that is not a leap year, or a birthday in the future. Save is checked against the same rules before the request

## Habits (`/api/habits`)

General-purpose habit tracking. Supports binary (did/didn't) and quantified (how much) habits. No reminders stored in DB — overdue habits surfaced in UI.

**Entities:**
- `Habit` — `Id (private set)`, `Name`, `Description?`, `TrackingType`, `TargetValue?`, `TargetUnit?`, `IsActive`, `CreatedAt`, `GoalDirection`, `WeeklyGoalDays?`, `UsesLabels`, `LinkedToWorkouts` (see [The habit linked to workouts](#the-habit-linked-to-workouts)), `SortOrder` (position in lists, 0 first; a new habit gets the highest + 1; lists are sorted by `SortOrder`, then by name)
- `HabitEntry` — `Id (private set)`, `HabitId`, `CompletedAt (DateOnly)`, `ActualValue?`, `Notes?`, `Labels` (`List<string>`, PostgreSQL `text[]`, empty when not used), `IsDone` (bool, default `true`; `false` records that a Binary habit was not done that day)
- `GoalDirection` enum (`Contracts`) — `AtLeast`, `AtMost`. In JSON a number (`0`, `1`); in the database a string

**Goals and labels:**
- Quantified: the goal is `TargetValue` per day, `GoalDirection` says whether it is a minimum (steps) or a maximum (calories)
- Binary: the goal is `WeeklyGoalDays` (1 to 7, optional) days per week, as a minimum or a maximum
- `UsesLabels` (Binary only): entries carry free-text labels, for example the type of training or the supplements taken. An entry counts as done with or without labels; the labels describe it
- The service enforces the type rules on create and update: a Quantified habit stores no `WeeklyGoalDays` and `UsesLabels = false`; a Binary habit stores no target. Entries of a habit without `UsesLabels` store no labels. `IsDone` comes from `LogEntryRequest` and `UpdateEntryRequest` (default `true`); a Quantified entry is always stored with `IsDone = true`, and a not-done entry stores no labels
- Labels are trimmed; empty labels and duplicates that differ only in case are dropped. At most 10 labels of up to 30 characters (`[MaxLength]` and `[ItemMaxLength]` from `Contracts/Common`, `400` otherwise)
- `CreateHabitRequest` and `UpdateHabitRequest` have defaults for the three new fields (`AtLeast`, `null`, `false`), so older callers still work. `PUT` replaces all fields, so a caller that leaves them out resets them
- `TrackingType` enum — `Binary`, `Quantified`. It is in `Contracts`, because the DTOs use it. In JSON it is a number (`0` = `Binary`, `1` = `Quantified`); in the database it is stored as a string

**EF Constraints:**
- `Habit.Name` — required, max 25 chars, stored as string enum for `TrackingType`
- `HabitEntry` — unique index on `(HabitId, CompletedAt)` — one entry per habit per day
- Cascade delete: deleting a habit deletes all its entries
- `Habit.Description` max 50, `Habit.TargetUnit` max 10, `HabitEntry.Notes` max 500. `CreateHabitRequest` and `UpdateHabitRequest` both limit `TargetUnit` to 10, the column length (until 2026-12-22 the create request allowed 50, and a longer unit failed with `500` from the database)

**Endpoints:**
| Method | Route | Auth | Description |
|---|---|---|---|
| GET | `/api/habits` | Yes | List active habits (`?includeInactive=true` for all), sorted by `SortOrder`, then name |
| PUT | `/api/habits/order` | Yes | `ReorderHabitsRequest(HabitIds)`: the listed habits get `SortOrder` 0, 1, 2… in that order, the others follow in their current order; unknown ids are ignored. `204` |
| GET | `/api/habits/{id}` | Yes | Get single habit |
| POST | `/api/habits` | Yes | Create habit |
| PUT | `/api/habits/{id}` | Yes | Update habit (TrackingType cannot be changed). For a Binary habit, `TargetValue` and `TargetUnit` are ignored and stored as null, as on create |
| DELETE | `/api/habits/{id}` | Yes | Delete habit + all entries (cascade) |
| POST | `/api/habits/{id}/entries` | Yes | Log a completion for a date. `404` if the habit does not exist; `409` with `{ message }` (date as `yyyy-MM-dd`) if the date already has an entry |
| PUT | `/api/habits/{id}/entries/{entryId}` | Yes | Change an entry's `ActualValue`, `Notes`, `Labels` and `IsDone` (`UpdateEntryRequest`; all fields are replaced, `IsDone` defaults to `true`); the date cannot be changed. `404` if the habit or the entry does not exist |
| DELETE | `/api/habits/{id}/entries/{entryId}` | Yes | Remove a log entry |
| GET | `/api/habits/{id}/entries` | Yes | List entries (`?from=&to=` date filters, `?today=` for the habit linked to workouts) |
| GET | `/api/habits/entries?from=&to=` | Yes | Entries of all habits in the range, both dates included, sorted by date and habit. Both dates required, at most 366 days apart, `400` otherwise. `?today=` as above. For the month view |
| GET | `/api/habits/{id}/labels` | Yes | Labels used in the habit's entries, most used first, then by name. `404` if the habit does not exist |
| GET | `/api/habits/stats` | Yes | Stats for all active habits in one call (`?includeInactive=true` for all, `?today=YYYY-MM-DD`), sorted like `/api/habits` |
| GET | `/api/habits/{id}/stats` | Yes | Stats: week streaks, weeks on track, goal rates, total (`?today=YYYY-MM-DD` sets the reference date) |

**The habit linked to workouts:**

Decided 2026-12-22, owner's request: training is tracked as workouts, and one habit shows them in the habit lists.

- `CreateHabitRequest.LinkedToWorkouts` (default `false`), returned in `HabitResponse`. Only a Binary habit can be linked (for a Quantified habit the flag is ignored), and only one habit: a second one returns `409`. It is set only on create; `UpdateHabitRequest` has no such field
- A linked habit has no labels (`UsesLabels` is always `false`) and is always first in every list (`ORDER BY LinkedToWorkouts DESC, SortOrder, Name`), whatever `SortOrder` says
- It has no stored entries. `POST`, `PUT` and `DELETE` on its entries return `409` ("This habit is filled in from the workouts. Log a workout instead.")
- The entry endpoints compute its entries: a done entry for each date with at least one workout, with the type names as `Labels`, and a not-done entry for each past day without a workout, from the day the habit was created (or the first workout, if earlier) to the day before `today` (the `today` query parameter, else the server's UTC date). Today is open until it has a workout. These entries have `Id` 0
- The stats use the same computed entries, so streaks and rates count rest days as not done

**Statistics (computed on the fly):**

"Today" is the `today` query parameter when given, otherwise the server's UTC date. A client should always send the user's local date, so streaks and rates match the date it logs entries under.

The service loads all entries of the habits and computes everything in memory (`HabitService.BuildStats`). Since 2026-12-22 the stats follow the weekly goals; before, they counted days in a row with a done entry and days with a done entry.

A habit starts on the day it was created, or on its first entry if that is earlier (imported entries). Weeks are judged with `HabitWeek.Evaluate` (`Contracts/Features/Habits/HabitWeek.cs`), the same rules as the summary rows of the month view: a week is on track, missed, or open (not decided, for example a finished week with days missing). A habit without a goal has 0 in all week fields.

- `TotalCompletions` — count of all done entries (for Quantified: all entries)
- `CurrentWeekStreak` — finished weeks on track in a row, counted back from the last finished week. The current week adds 1 once it is on track, and makes the streak 0 once it is missed; while it is open it does not count
- `LongestWeekStreak` — the longest run of weeks on track, the current week included when it is on track
- `RecentWeeksOnTrack`, `RecentWeeks` — of the last finished weeks since the habit started (at most 12), how many were on track and how many were counted
- `GoalRateLast7Days`, `GoalRateLast30Days` — share of days, 0 to 100 (one decimal), that met the day's part of the goal: a value within the target (Quantified; any value without a target), a day marked not done (Binary "at most" with a goal), or a day marked done (other Binary habits). Days before the habit started are not counted; today is counted only once it has an entry, so a day that is not over does not lower the rate. A past day without an entry counts as not met
- `CompletedToday` — true when today has a done entry
- `TodayEntry` — the entry for "today" (`HabitEntryResponse`, done or not done), or `null`. A client needs its id to change or undo today's entry

**Migrations applied:**
- `InitialCreate` — empty initial migration
- `AddUsers` — users table
- `AddHabits` — habits + habit_entries tables with unique index
- `AddHabitGoalsAndLabels` (2026-12-22) — `Habits.GoalDirection` (existing rows `AtLeast`), `Habits.WeeklyGoalDays`, `Habits.UsesLabels`, `HabitEntries.Labels` (existing rows `{}`)
- `AddHabitEntryIsDone` (2026-12-22) — `HabitEntries.IsDone` (boolean, default `true`, so existing entries are done). The configuration uses `HasDefaultValue(true).ValueGeneratedNever()`, so EF always sends the value and `false` is stored
- `AddHabitSortOrder` (2026-12-22) — `Habits.SortOrder` (integer, existing rows 0, so they stay sorted by name)
- `AddWorkouts` (2026-12-22) — `Habits.LinkedToWorkouts` (boolean, default `false`), and the workout tables (see [Workouts](#workouts-apiworkouts))

---

## To-dos (`/api/todos`)

A to-do list with priorities and deadlines. Decided 2026-12-22. Reminders are not stored and not sent: the dashboard and the To-do page show what is overdue or due soon.

**Entities:**
- `TodoItem` — `Id (private set)`, `Title` (max 200), `Notes?` (max 1000), `Priority` (`TodoPriority`), `DueDate?` (`DateOnly`, the user's local date), `IsCompleted`, `CompletedAt?` (UTC, set only while completed), `ArchivedAt?` (UTC, set while archived), `CreatedAt`
- `TodoPriority` enum (`Contracts`) — `Low`, `Medium`, `High`. In JSON a number (`0`, `1`, `2`); in the database a string (max 10)

**Rules:**
- Title and notes are trimmed; empty notes are stored as null
- Completing sets `CompletedAt` to now; completing again keeps the first time. Reopening clears it
- An archived to-do is not in `GET /api/todos` but in `GET /api/todos/archived`. It is deleted when it has been archived for more than `TodoResponse.ArchivedDaysKept` (7) days. There is no background job (the app scales to zero): `GET /api/todos` and `GET /api/todos/archived` delete expired to-dos first. Open and completed to-dos can both be archived
- `GET /api/todos` sorts open to-dos first (deadline, none last; then priority, high first; then the oldest), then completed ones (the last completed first). Priority is stored as text, so the service sorts in memory

**Endpoints:**
| Method | Route | Auth | Description |
|---|---|---|---|
| GET | `/api/todos` | Yes | Open and completed to-dos that are not archived |
| GET | `/api/todos/archived` | Yes | Archived to-dos, the last archived first |
| GET | `/api/todos/{id}` | Yes | Get single to-do |
| POST | `/api/todos` | Yes | `CreateTodoRequest(Title, Notes?, Priority = Medium, DueDate?)`. `201` |
| PUT | `/api/todos/{id}` | Yes | `UpdateTodoRequest`, the same fields; all are replaced. Does not change completed or archived |
| DELETE | `/api/todos/{id}` | Yes | Delete at once. `204` |
| POST | `/api/todos/{id}/complete` | Yes | Mark as completed. Returns `TodoResponse` |
| POST | `/api/todos/{id}/reopen` | Yes | Mark as open. Returns `TodoResponse` |
| POST | `/api/todos/{id}/archive` | Yes | Archive. Returns `TodoResponse` |
| POST | `/api/todos/{id}/restore` | Yes | Move back from the archive. Returns `TodoResponse` |
| POST | `/api/todos/archive-completed` | Yes | Archive all completed to-dos that are not archived. Returns `ArchiveCompletedResponse(Archived)` |

All endpoints with an id return `404` when the to-do does not exist. `TodoResponse(Id, Title, Notes?, Priority, DueDate?, IsCompleted, CompletedAt?, ArchivedAt?, CreatedAt)`.

**Migrations applied:**
- `AddTodoItems` (2026-12-22) — `TodoItems` table

---

## Workouts (`/api/workouts`)

A log of workouts by type, with statistics. Decided 2026-12-22. No sets, repetitions or weights: a workout is a date and a type ("Gym push power"), with an optional duration and notes.

**Entities** (`Application/Features/Workouts/`):
- `WorkoutType` — `Id (private set)`, `Name` (max 40, unique ignoring case), `Kind` (`WorkoutKind`), `MuscleGroups` (`List<MuscleGroup>`, PostgreSQL `text[]` of the names, distinct and in enum order), `IsActive`, `CreatedAt`
- `Workout` — `Id (private set)`, `Date` (`DateOnly`, the user's local date), `WorkoutTypeId`, `DurationMinutes?` (1 to 1440), `Notes?` (max 500), `CreatedAt`. Several workouts per day are allowed. Index on `Date`
- `WorkoutKind` enum (`Contracts`) — `Strength`, `Cardio`, `Mobility`. `MuscleGroup` enum (`Contracts`) — `Chest`, `Shoulders`, `Biceps`, `Triceps`, `Forearms`, `UpperBack`, `LowerBack`, `Core`, `Glutes`, `Quadriceps`, `Hamstrings`, `Calves` (a fixed list). Numbers in JSON, strings in the database
- The foreign key from `Workout` to `WorkoutType` is `Restrict`: a type with workouts cannot be deleted (`409`); set it inactive instead. Inactive types are not offered for new workouts; their workouts stay in the log and the statistics

**Endpoints:**
| Method | Route | Auth | Description |
|---|---|---|---|
| GET | `/api/workouts/types` | Yes | Active types by name (`?includeInactive=true` for all). `WorkoutTypeResponse(Id, Name, Kind, MuscleGroups, IsActive, CreatedAt, WorkoutCount)` |
| GET | `/api/workouts/types/{id}` | Yes | Single type |
| POST | `/api/workouts/types` | Yes | `CreateWorkoutTypeRequest(Name, Kind, MuscleGroups?)`. `201`; `409` when the name exists |
| PUT | `/api/workouts/types/{id}` | Yes | `UpdateWorkoutTypeRequest(Name, Kind, MuscleGroups, IsActive)`; all fields are replaced. `409` when the name exists |
| DELETE | `/api/workouts/types/{id}` | Yes | `204`; `409` when the type has workouts |
| GET | `/api/workouts` | Yes | Workouts, newest first (date, then creation time), `?from=&to=&typeId=` all optional; `400` when `from` is after `to`. `WorkoutResponse(Id, Date, WorkoutTypeId, WorkoutTypeName, Kind, MuscleGroups, DurationMinutes?, Notes?, CreatedAt)` |
| GET | `/api/workouts/{id}` | Yes | Single workout |
| POST | `/api/workouts` | Yes | `LogWorkoutRequest(Date, WorkoutTypeId, DurationMinutes?, Notes?)`. `201`; `400` when the type does not exist. Notes are trimmed, empty notes are stored as null |
| PUT | `/api/workouts/{id}` | Yes | `UpdateWorkoutRequest`, the same fields; all are replaced |
| DELETE | `/api/workouts/{id}` | Yes | `204` |
| GET | `/api/workouts/stats` | Yes | `?from=&to=&typeId=` as for the list. `WorkoutStatsResponse(Workouts, DaysWithWorkout, TotalMinutes, FirstDate?, ByType, ByKind, ByMuscleGroup)` |

All endpoints with an id return `404` when it does not exist.

**Statistics:** `ByType` (`WorkoutTypeCount(WorkoutTypeId, Name, Kind, Workouts, Minutes)`, most workouts first) has only types with workouts in the period. `ByKind` and `ByMuscleGroup` have every value, also with 0, in enum order. A workout counts once for each muscle group of its type, by the type's muscle groups as they are now. `FirstDate` is the first workout in the filter.

**Migrations applied:**
- `AddWorkouts` (2026-12-22) — `WorkoutTypes` and `Workouts` tables, `Habits.LinkedToWorkouts`

---

## Body log (`/api/body`)

Body measurements over time. Added 2026-12-23. The user creates the measures (no fixed list of body parts): "Weight" in kg, "Waist" in cm, "Body fat" in %.

**Entities** (`Application/Features/Body/`):
- `BodyMeasure` — `Id (private set)`, `Name` (2 to 30, unique ignoring case), `Unit` (1 to 10), `Goal` (`BodyGoal`), `TargetValue?` (numeric(7,2); stored only with a goal), `IsActive`, `CreatedAt`
- `BodyMeasurement` — `Id (private set)`, `BodyMeasureId`, `Date` (`DateOnly`, the user's local date), `Value` (numeric(7,2), 0.01 to 99,999.99), `Notes?` (max 200), `CreatedAt`. One per measure and day (unique index `BodyMeasureId + Date`). Deleting a measure deletes its measurements (cascade)
- `BodyGoal` enum (`Contracts`) — `None`, `Decrease`, `Increase`: whether a change is shown green or red. In JSON a number, in the database a string (max 10)

**Endpoints:**
| Method | Route | Auth | Description |
|---|---|---|---|
| GET | `/api/body/measures` | Yes | Active measures in the order they were created; `?includeInactive=true` for all |
| GET | `/api/body/measures/{id}` | Yes | One measure |
| POST | `/api/body/measures` | Yes | `CreateBodyMeasureRequest(Name, Unit, Goal = None, TargetValue?)`. `201`; `409` when the name exists |
| PUT | `/api/body/measures/{id}` | Yes | `UpdateBodyMeasureRequest(Name, Unit, Goal, TargetValue?, IsActive)`. `409` when the name exists |
| DELETE | `/api/body/measures/{id}` | Yes | Deletes the measure and its measurements. `204` |
| GET | `/api/body/measurements` | Yes | Newest first; `?from=&to=&measureId=`, all optional; `400` when `from` is after `to` |
| GET | `/api/body/measurements/{id}` | Yes | One measurement |
| POST | `/api/body/measurements` | Yes | `LogMeasurementsRequest(Date, Values)` with `MeasurementValue(MeasureId, Value, Notes?)`, at least one. A measure that has a measurement on that date gets the new value and notes. Returns the saved measurements. `400` when a measure does not exist or is named twice |
| PUT | `/api/body/measurements/{id}` | Yes | `UpdateMeasurementRequest(Date, Value, Notes?)`. `409` when the measure already has a measurement on the new date |
| DELETE | `/api/body/measurements/{id}` | Yes | `204` |

All endpoints with an id return `404` when it does not exist. `BodyMeasureResponse(Id, Name, Unit, Goal, TargetValue?, IsActive, CreatedAt, MeasurementCount)`, `BodyMeasurementResponse(Id, MeasureId, Date, Value, Notes?, CreatedAt)`. Statistics (change, lowest, highest, average, distance to the target) are computed in the browser from the measurements.

**Migrations applied:**
- `AddBodyLog` (2026-12-23) — `BodyMeasures` and `BodyMeasurements` tables

---

## Birthdays (`/api/birthdays`)

Birthdays of family and friends. Added 2026-12-24.

**Entities** (`Application/Features/Birthdays/`):
- `Birthday` — `Id (private set)`, `Name` (2 to 50; not unique, two people can have the same name), `Month` (1 to 12), `Day` (1 to 31), `Year?` (the birth year, 1900 or later, not in the future), `Notes?` (max 500, for example gift ideas), `CreatedAt`

**Rules** (`Contracts/Features/Birthdays/BirthdayCalendar.cs`, shared by the API and the client):
- The date must exist: 31 April does not, 29 February does without a year or with a leap year (`Exists`). A year in the future is rejected; the API allows one day ahead, because it uses the UTC date and the user's local date can be a day later
- The next birthday is today or later (`Next`). 29 February is on 28 February in years that are not leap years (owner's decision 2026-12-24)
- The age is the age on the next birthday (`AgeOn`); null without a year

**Endpoints:**
| Method | Route | Auth | Description |
|---|---|---|---|
| GET | `/api/birthdays` | Yes | All birthdays, by month, day and name. The next date and the age depend on the user's local date, so the client computes them |
| GET | `/api/birthdays/{id}` | Yes | One birthday |
| POST | `/api/birthdays` | Yes | `CreateBirthdayRequest(Name, Month, Day, Year?, Notes?)`. `201`; `400` with `{ message }` when the date does not exist or is in the future |
| PUT | `/api/birthdays/{id}` | Yes | `UpdateBirthdayRequest(Name, Month, Day, Year?, Notes?)`. `400` as for POST |
| DELETE | `/api/birthdays/{id}` | Yes | `204` |

All endpoints with an id return `404` when it does not exist. `BirthdayResponse(Id, Name, Month, Day, Year?, Notes?, CreatedAt)`. Name and notes are trimmed; empty notes are stored as null.

**Migrations applied:**
- `AddBirthdays` (2026-12-24) — `Birthdays` table

---

## Data (`/api/data`)

Export and import of all habit data, workouts and to-dos as a JSON file, for backups and for moving data. No tables of its own: `DataService` (`Infrastructure/Features/Data/`) reads and writes habits, entries, workout types, workouts and to-dos.

**Endpoints:**
| Method | Route | Auth | Description |
|---|---|---|---|
| GET | `/api/data/export` | Yes | All habits (sorted like `/api/habits`), each with its entries from `from` to `to` (both included, each optional; `400` when `from` is after `to`), all workout types, the workouts from `from` to `to`, and all to-dos, archived ones included (the dates do not apply to them). Returned as a file download (`Content-Disposition: attachment`), indented JSON, named `everything-export-all.json` or `everything-export-{from}_{to}.json` |
| POST | `/api/data/import` | Yes | `ImportRequest`, at most 20 MB. Returns `ImportResult`. `400` with validation errors when the file breaks a field limit or has another `FormatVersion` |

**DTOs** (`Contracts/Features/Data/DataDtos.cs`):
- `DataExport(FormatVersion, ExportedAt, From?, To?, Habits, Todos?, WorkoutTypes?, Workouts?)` — the file. `WorkoutTypes` and `Workouts` were added on 2026-12-22, optional like `Todos`. `FormatVersion` is 1 (`DataExport.CurrentFormatVersion`); raise it when older files can no longer be read. `Todos` was added on 2026-12-22 without raising the version: it is optional, so files exported before still import. No database ids: habits are matched by name, to-dos by title and creation time
- `ExportHabit(Name, Description?, TrackingType, TargetValue?, TargetUnit?, IsActive, CreatedAt, GoalDirection, WeeklyGoalDays?, UsesLabels, Entries, LinkedToWorkouts = false)` — the linked habit is exported without entries. `TrackingType` and `GoalDirection` are written as text (`"Binary"`, `"AtMost"`) with a `JsonStringEnumConverter` on the property, unlike the rest of the API, so the file is readable and does not depend on the order of the enum values. The same field limits as `CreateHabitRequest`
- `ExportEntry(Date, ActualValue?, Notes?, Labels?, IsDone)` — the same limits as `LogEntryRequest`; `Labels` is left out when empty
- `ExportTodo(Title, Notes?, Priority, DueDate?, IsCompleted, CompletedAt?, ArchivedAt?, CreatedAt)` — `Priority` as text (`"High"`); the same limits as `CreateTodoRequest`
- `ExportWorkoutType(Name, Kind, MuscleGroups, IsActive, CreatedAt)` — `Kind` and the muscle groups as text (`"Strength"`, `"UpperBack"`)
- `ExportWorkout(Date, WorkoutType, DurationMinutes?, Notes?, CreatedAt)` — `WorkoutType` is the type's name
- `ExportBodyMeasure(Name, Unit, Goal, TargetValue?, IsActive, CreatedAt, Measurements)` and `ExportBodyMeasurement(Date, Value, Notes?, CreatedAt)` — `DataExport.BodyMeasures`, added 2026-12-23, optional like `Todos`; `Goal` as text (`"Decrease"`). Export: all measures, each with its measurements from `from` to `to`. Import: measures matched by name ignoring case (a missing one is created as in the file, an existing one keeps its settings); measurements in the period matched by measure and date, replaced or skipped like entries. `ImportResult` has `BodyMeasuresCreated`, `BodyMeasurementsCreated`, `BodyMeasurementsReplaced`, `BodyMeasurementsSkipped` (all default 0, added at the end)
- `ExportBirthday(Name, Month, Day, Year?, Notes?, CreatedAt)` — `DataExport.Birthdays`, added 2026-12-24, optional like `Todos`. Export: all birthdays, the dates do not apply. Import: all of them; matched by name ignoring case, day and month, replaced or skipped like to-dos; a birthday whose date does not exist (29 February 2001) is skipped. `ImportResult` has `BirthdaysCreated`, `BirthdaysReplaced`, `BirthdaysSkipped` (all default 0, added at the end)
- `ImportRequest(Data, From?, To?, ReplaceExisting)` — only entries, workouts and measurements of the file from `From` to `To` are imported; to-dos, workout types, body measures and birthdays are always all imported
- `ImportResult(HabitsCreated, EntriesCreated, EntriesReplaced, EntriesSkipped, HabitsWithOtherType, TodosCreated, TodosReplaced, TodosSkipped, WorkoutTypesCreated, WorkoutsCreated, WorkoutsReplaced, WorkoutsSkipped)`

**Import rules:**
- One transaction: everything is imported, or nothing
- A habit is matched by name, ignoring case. A habit that does not exist is created as defined in the file, after the existing habits in the order. An existing habit keeps its settings
- An existing habit with another tracking type is not changed; its name is returned in `HabitsWithOtherType` and its entries are skipped
- An entry on a date that already has one: replaced when `ReplaceExisting`, otherwise skipped and counted in `EntriesSkipped`. Two entries of one habit on the same date in the file: the last one is used
- A to-do with the same title and `CreatedAt` as an existing one is the same to-do: replaced when `ReplaceExisting`, otherwise skipped. Others are created with all their fields, including the completed and archived state. `CompletedAt` is stored only when `IsCompleted` (the creation time if the file has none). An imported to-do archived more than 7 days ago is deleted the next time a list is read
- A habit linked to workouts is created linked only when no linked habit exists yet; entries in the file for a linked habit are skipped
- A workout type is matched by name, ignoring case; a missing type is created (unknown muscle group names are ignored). An existing type keeps its settings
- A workout with the same type, date and `CreatedAt` as an existing one is the same workout: replaced when `ReplaceExisting`, otherwise skipped. A workout whose type is neither in the app nor in the file is skipped
- The same rules as logging an entry: a Quantified entry is always done; labels only for habits with `UsesLabels` and only when done, trimmed and without duplicates. In addition, a value is imported only for Quantified habits (`POST .../entries` stores a value sent for a Binary habit)
