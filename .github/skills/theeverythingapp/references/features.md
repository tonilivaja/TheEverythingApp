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

- **App bar**: the app name; when signed in, also a menu button for the navigation drawer, the username, and a sign-out button
- **Navigation drawer** (only when signed in): Home, Habits. `DrawerVariant.Responsive`: always shown on wide screens, an overlay on narrow screens
- `/`: a home page with a link to Habits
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

- `/habits` (`HabitsPage`): loads `GET /api/habits` and `GET /api/habits/stats` in parallel and shows one card per habit, sorted by name, inactive habits last
  - A checkbox per habit for "done today". Checking a Binary habit without labels logs an entry for today at once. Checking a Quantified habit or a habit with labels opens the entry dialog with today's date fixed and the amount filled in with the target. Unchecking deletes today's entry (its id comes from `TodayEntry` in the stats). Inactive habits have the checkbox disabled
  - The card shows the name (a link to the details page), the description, the goal (for example "At least 4 days per week"), today's amount, labels and notes, and the stats: current and longest streak, total, and the 7-day and 30-day completion rates
  - A menu per habit: Log entry (any date up to today), Details and history, Edit, Delete
  - "Show inactive" switch (`includeInactive=true`), and a "New habit" button
- `/habits/{id}` (`HabitDetailsPage`): the habit's tracking type, goal, description and creation date; six stat tiles; the entry history (newest first, with a Labels column for habits with labels) with optional From and To dates; buttons for Log entry, Edit and Delete. Each entry can be deleted after a confirmation. Entries cannot be edited in the app yet (the API has `PUT .../entries/{entryId}` since 2026-12-22; the month view will use it); the page says to delete and log again. A habit that does not exist shows "This habit does not exist."
- `HabitDialog`: create or edit. Name (2 to 25), description (up to 50), tracking type (only when creating; shown read-only when editing), for Quantified a daily goal (At least / At most, target value, unit up to 10), for Binary a weekly goal (At least / At most, 1 to 7 days, optional) and "Record labels", and Active (only when editing). It always sends all goal fields, because `PUT` replaces them
- `EntryDialog`: date (up to today), amount (only for Quantified), labels (only for habits with labels, with `LabelsInput`), notes (up to 500). A duplicate date (`409`) shows "There is already an entry for {date}. A habit has at most one entry per day.", with the date in the app's display format
- `LabelsInput`: selected labels as chips (click × to remove), a text field to add a new one (Enter or +), and the labels used before (`GET .../labels`) as chips to add with one click. At most 10 labels of up to 30 characters. The entry dialog has a disabled hidden submit button, so Enter in the label field does not submit the form
- Deleting a habit asks for confirmation and suggests setting it inactive instead, to keep the history
- Errors from the API are shown in the dialog that caused them, or as a snackbar

---

## Habits (`/api/habits`)

General-purpose habit tracking. Supports binary (did/didn't) and quantified (how much) habits. No reminders stored in DB — overdue habits surfaced in UI.

**Entities:**
- `Habit` — `Id (private set)`, `Name`, `Description?`, `TrackingType`, `TargetValue?`, `TargetUnit?`, `IsActive`, `CreatedAt`, `GoalDirection`, `WeeklyGoalDays?`, `UsesLabels`
- `HabitEntry` — `Id (private set)`, `HabitId`, `CompletedAt (DateOnly)`, `ActualValue?`, `Notes?`, `Labels` (`List<string>`, PostgreSQL `text[]`, empty when not used)
- `GoalDirection` enum (`Contracts`) — `AtLeast`, `AtMost`. In JSON a number (`0`, `1`); in the database a string

**Goals and labels:**
- Quantified: the goal is `TargetValue` per day, `GoalDirection` says whether it is a minimum (steps) or a maximum (calories)
- Binary: the goal is `WeeklyGoalDays` (1 to 7, optional) days per week, as a minimum or a maximum
- `UsesLabels` (Binary only): entries carry free-text labels, for example the type of training or the supplements taken. An entry counts as done with or without labels; the labels describe it
- The service enforces the type rules on create and update: a Quantified habit stores no `WeeklyGoalDays` and `UsesLabels = false`; a Binary habit stores no target. Entries of a habit without `UsesLabels` store no labels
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
| PUT | `/api/habits/{id}/entries/{entryId}` | Yes | Change an entry's `ActualValue`, `Notes` and `Labels` (`UpdateEntryRequest`); the date cannot be changed. `404` if the habit or the entry does not exist |
| DELETE | `/api/habits/{id}/entries/{entryId}` | Yes | Remove a log entry |
| GET | `/api/habits/{id}/entries` | Yes | List entries (`?from=&to=` date filters) |
| GET | `/api/habits/entries?from=&to=` | Yes | Entries of all habits in the range, both dates included, sorted by date and habit. Both dates required, at most 366 days apart, `400` otherwise. For the month view |
| GET | `/api/habits/{id}/labels` | Yes | Labels used in the habit's entries, most used first, then by name. `404` if the habit does not exist |
| GET | `/api/habits/stats` | Yes | Stats for all active habits in one call (`?includeInactive=true` for all, `?today=YYYY-MM-DD`), sorted by name |
| GET | `/api/habits/{id}/stats` | Yes | Stats: streak, completion rates, total (`?today=YYYY-MM-DD` sets the reference date) |

**Statistics (computed on the fly):**

"Today" is the `today` query parameter when given, otherwise the server's UTC date. A client should always send the user's local date, so streaks and rates match the date it logs entries under.

- `TotalCompletions` — count of all entries
- `CurrentStreak` — consecutive days up to today (if today logged) or yesterday
- `LongestStreak` — longest consecutive run ever
- `CompletionRateLast7Days` — % of last 7 days completed, as a number from 0 to 100 (one decimal)
- `CompletionRateLast30Days` — % of last 30 days completed, same scale
- `CompletedToday` — boolean
- `TodayEntry` — the entry for "today" (`HabitEntryResponse`), or `null`. A client needs its id to undo today's entry

**Migrations applied:**
- `InitialCreate` — empty initial migration
- `AddUsers` — users table
- `AddHabits` — habits + habit_entries tables with unique index
- `AddHabitGoalsAndLabels` (2026-12-22) — `Habits.GoalDirection` (existing rows `AtLeast`), `Habits.WeeklyGoalDays`, `Habits.UsesLabels`, `HabitEntries.Labels` (existing rows `{}`)
