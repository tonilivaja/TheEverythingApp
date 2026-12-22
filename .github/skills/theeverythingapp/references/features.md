# Implemented Features

## Auth (`/api/auth`)

Single-user authentication. No refresh tokens (personal app — 1440 min expiry).

**Entities:**
- `User` — `Id`, `Username`, `PasswordHash`, `CreatedAt`

**Endpoints:**
| Method | Route | Auth | Description |
|---|---|---|---|
| POST | `/api/auth/register` | No | Create account (username min 3, max 15; password min 6) |
| POST | `/api/auth/login` | No | Sets the `jwt` httpOnly cookie; body is `{ username }`. `401` with `{ message }` on bad credentials |
| GET | `/api/auth/me` | Yes | Current user as `{ id, username }`. `401` if the cookie is missing/invalid or the user no longer exists |
| POST | `/api/auth/logout` | Yes | Deletes the `jwt` cookie, returns `204` |

**DTOs:**
- `RegisterRequest`, `LoginRequest` — username + password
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
- **Sidebar** (`MudDrawer`, only when signed in): the logo (`Layout/AppLogo.razor`) and "Everything" at the top; Dashboard under "Overview", Month view and Habits under "Habits"; at the bottom the user's initial and name with a sign-out button. `DrawerVariant.Responsive` with `DrawerClipMode.Never`: full window height next to the top bar on wide screens, an overlay on narrow screens
- `/` (`Pages/Home.razor`, "Dashboard"): loads the active habits, `GET /api/habits/stats` and the entries of the current week in parallel
  - Four numbers: logged today (habits with an entry today, done or not done, of all active habits), on track this week (green week summaries of the habits with a goal; the note counts the red ones), the average 7-day completion rate, and the best current streak with the habit's name
  - "This week": a table with one row per habit and one column per day (Monday to Sunday, today highlighted): ✓, ✗, the amount, or "–" for a past day without an entry; the last column is the week summary from `MonthGrid.Summarize` as a status label. The cells cannot be edited; "Fill in" opens the month view
- `/login`: username and password. Bad credentials show "Invalid username or password." Any other failure shows the HTTP status code
- `/register`: username (3 to 15 characters), password (at least 6), and confirm password. After registering, the app logs in automatically. `409` shows "The username '...' is already taken."
- A "Not found" page for any route that does not exist
- **Session**: on start, the app calls `GET /api/auth/me` once. Every page except login, register and not found requires a signed-in user; opening one without a session redirects to `/login?returnUrl=...`, and after login the app returns to that page. Opening `/login` or `/register` while signed in goes to the return page or `/`
- **Sign out**: calls `POST /api/auth/logout` and goes to `/login`
- **Expired session**: when any API call outside `api/auth/` returns `401`, the app marks the user as signed out and redirects to `/login`
- Installable as a PWA (manifest, icons, a service worker that caches the app files in the published build)

Implementation: `CookieAuthenticationStateProvider` and `SessionExpiredHandler` in `Web/Features/Auth/`; see [architecture.md](./architecture.md#frontend-authentication).

### Habits pages

In `Web/Features/Habits/`. All API calls go through `HabitsClient`. "Today" is always the device's local date (`LocalDate.Today`), sent as `today` to the stats endpoints.

- `/habits/month` and `/habits/month/{year}/{month}` (`HabitsMonthPage`): the month view. The rules are in `MonthGrid.cs`; the decisions are in [roadmap.md](./roadmap.md#habits-month-view)
  - `/habits/month` shows the month of the current week (by the rule below, on Tuesday 2026-12-01 that is November). A year outside 2000–2100 or a month outside 1–12 also shows it
  - Weeks run Monday to Sunday and belong to the month in which their Monday falls, so a page shows 4 or 5 weeks and can include days of the next month. Days of another month show the month name ("Fri 1 Jan")
  - Loads `GET /api/habits?includeInactive=true` and `GET /api/habits/entries` (Monday of the first week to Sunday of the last) in parallel. Columns: active habits, plus inactive habits that have entries in these weeks, in creation order. Each header shows the name (a link to the details page) and the goal in short form ("≤ 2,200 kcal", "≥ 4/7")
  - One table for the whole month: one row per day and a summary row ("Week {ISO week number}") after each Sunday. The table scrolls in both directions inside its own box; the header row and the day column stay in place. Today's row is highlighted; when the page shows the current month it scrolls to today's row on load
  - Cells: ✓ for a done Binary entry (its labels instead for a habit with labels), a red ✗ for a not-done Binary entry, the amount for a Quantified entry, "–" for a past day without an entry (Binary) or without a value (Quantified). Notes are shown as a tooltip. Future days cannot be edited
  - Tapping a cell: a Binary habit without labels changes at once: empty → done (`POST`) → not done (`PUT` with `IsDone = false`) → empty (`DELETE`). Any other habit opens `EntryDialog` for that day: a new entry starts with an empty amount (not the target), an existing entry is edited with `PUT .../entries/{entryId}` and can be deleted. After a change the page reloads the entries
  - Summary row (`MonthGrid.Summarize`):
    - Binary: "N/7", N = done days. Each day is done, not done, or open (no entry). With a goal, the color is shown as soon as the open days cannot change it, also in the current week: "at least" is green when done ≥ goal and red when done + open < goal; "at most" is red when done > goal and green when done + open ≤ goal. Otherwise the current week is neutral and a finished week with open days shows "N missing", neutral. Without a goal: "N/7" without color, or "N missing" for a finished week with open days
    - Quantified, finished week: the average per day when all 7 days have a value, green or red against the target (exact average; the text is rounded to whole numbers from 100 up, else one decimal). With missing values: "N missing", neutral
    - Quantified, current week: the average so far, neutral
    - No goal: no color. Future weeks: empty
- `/habits` (`HabitsPage`): loads `GET /api/habits` and `GET /api/habits/stats` in parallel and shows one list with a row per habit, sorted by name, inactive habits last. On wide screens the list has a header row (Today, Habit, Streak, 7 days, 30 days) and the stats are columns; on phones the stats are a row below the name, each with its label
  - A checkbox per habit for "done today" (`CompletedToday`). Checking a Binary habit without labels logs an entry for today at once; if today is marked not done, it changes that entry to done (a habit with labels opens the dialog for the entry, set to Done). A not-done day shows "Today: Not done". Checking a Quantified habit or a habit with labels opens the entry dialog with today's date fixed and the amount filled in with the target. Unchecking deletes today's entry (its id comes from `TodayEntry` in the stats). Inactive habits have the checkbox disabled
  - A row shows the name (a link to the details page), the goal and the description, today's amount, labels and notes, and the stats: current streak with the longest below it, and the 7-day and 30-day completion rates. A caption below the list explains the stats
  - A menu per habit: Log entry (any date up to today), Details and history, Edit, Delete
  - "Show inactive" switch (`includeInactive=true`), and buttons for the month view (hidden on phones; it is in the drawer) and "New habit"
- `/habits/{id}` (`HabitDetailsPage`): a back link to Habits, the name and description, buttons for Edit, Delete and Log entry; the type, goal, status and creation date; six stat tiles; the entry history (newest first, with a Labels column for habits with labels) with optional From and To dates; buttons for Log entry, Edit and Delete. Each entry can be deleted after a confirmation. Entries are edited in the month view; the page says so. A habit that does not exist shows "This habit does not exist."
- `HabitDialog`: create or edit. Name (2 to 25), description (up to 50), tracking type (only when creating; shown read-only when editing), for Quantified a daily goal (At least / At most, target value, unit up to 10), for Binary a weekly goal (At least / At most, 1 to 7 days, optional) and "Record labels", and Active (only when editing). It always sends all goal fields, because `PUT` replaces them
- `EntryDialog`: logs an entry, or edits one when `Entry` is set (then the date is fixed and there is a Delete button). Date (up to today), Done / Not done (only for Binary, a `MudToggleGroup`; `MarkAsDone` opens a not-done entry as done), amount (only for Quantified), labels (only for habits with labels when Done, with `LabelsInput`), notes (up to 500). A duplicate date (`409`) shows "There is already an entry for {date}. A habit has at most one entry per day.", with the date in the app's display format
- `LabelsInput`: selected labels as chips (click × to remove), a text field to add a new one (Enter or +), and the labels used before (`GET .../labels`) as chips to add with one click. At most 10 labels of up to 30 characters. The entry dialog has a disabled hidden submit button, so Enter in the label field does not submit the form
- Deleting a habit asks for confirmation and suggests setting it inactive instead, to keep the history
- Errors from the API are shown in the dialog that caused them, or as a snackbar

---

## Habits (`/api/habits`)

General-purpose habit tracking. Supports binary (did/didn't) and quantified (how much) habits. No reminders stored in DB — overdue habits surfaced in UI.

**Entities:**
- `Habit` — `Id (private set)`, `Name`, `Description?`, `TrackingType`, `TargetValue?`, `TargetUnit?`, `IsActive`, `CreatedAt`, `GoalDirection`, `WeeklyGoalDays?`, `UsesLabels`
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
| GET | `/api/habits` | Yes | List active habits (`?includeInactive=true` for all) |
| GET | `/api/habits/{id}` | Yes | Get single habit |
| POST | `/api/habits` | Yes | Create habit |
| PUT | `/api/habits/{id}` | Yes | Update habit (TrackingType cannot be changed). For a Binary habit, `TargetValue` and `TargetUnit` are ignored and stored as null, as on create |
| DELETE | `/api/habits/{id}` | Yes | Delete habit + all entries (cascade) |
| POST | `/api/habits/{id}/entries` | Yes | Log a completion for a date. `404` if the habit does not exist; `409` with `{ message }` (date as `yyyy-MM-dd`) if the date already has an entry |
| PUT | `/api/habits/{id}/entries/{entryId}` | Yes | Change an entry's `ActualValue`, `Notes`, `Labels` and `IsDone` (`UpdateEntryRequest`; all fields are replaced, `IsDone` defaults to `true`); the date cannot be changed. `404` if the habit or the entry does not exist |
| DELETE | `/api/habits/{id}/entries/{entryId}` | Yes | Remove a log entry |
| GET | `/api/habits/{id}/entries` | Yes | List entries (`?from=&to=` date filters) |
| GET | `/api/habits/entries?from=&to=` | Yes | Entries of all habits in the range, both dates included, sorted by date and habit. Both dates required, at most 366 days apart, `400` otherwise. For the month view |
| GET | `/api/habits/{id}/labels` | Yes | Labels used in the habit's entries, most used first, then by name. `404` if the habit does not exist |
| GET | `/api/habits/stats` | Yes | Stats for all active habits in one call (`?includeInactive=true` for all, `?today=YYYY-MM-DD`), sorted by name |
| GET | `/api/habits/{id}/stats` | Yes | Stats: streak, completion rates, total (`?today=YYYY-MM-DD` sets the reference date) |

**Statistics (computed on the fly):**

"Today" is the `today` query parameter when given, otherwise the server's UTC date. A client should always send the user's local date, so streaks and rates match the date it logs entries under.

Only done entries (`IsDone = true`) count for the totals, streaks and rates.

- `TotalCompletions` — count of all done entries
- `CurrentStreak` — consecutive days up to today (if today logged) or yesterday
- `LongestStreak` — longest consecutive run ever
- `CompletionRateLast7Days` — % of last 7 days completed, as a number from 0 to 100 (one decimal)
- `CompletionRateLast30Days` — % of last 30 days completed, same scale
- `CompletedToday` — true when today has a done entry
- `TodayEntry` — the entry for "today" (`HabitEntryResponse`, done or not done), or `null`. A client needs its id to change or undo today's entry

**Migrations applied:**
- `InitialCreate` — empty initial migration
- `AddUsers` — users table
- `AddHabits` — habits + habit_entries tables with unique index
- `AddHabitGoalsAndLabels` (2026-12-22) — `Habits.GoalDirection` (existing rows `AtLeast`), `Habits.WeeklyGoalDays`, `Habits.UsesLabels`, `HabitEntries.Labels` (existing rows `{}`)
- `AddHabitEntryIsDone` (2026-12-22) — `HabitEntries.IsDone` (boolean, default `true`, so existing entries are done). The configuration uses `HasDefaultValue(true).ValueGeneratedNever()`, so EF always sends the value and `false` is stored
