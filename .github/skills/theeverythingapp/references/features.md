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

`TheEverythingApp.Web`, served by the API at `/`. It has the app shell and the auth pages; there are no feature pages yet, so the habits endpoints are still used from the Scalar UI.

- **App bar**: the app name; when signed in, also a menu button for the navigation drawer, the username, and a sign-out button
- **Navigation drawer** (only when signed in): Home. `DrawerVariant.Responsive`: always shown on wide screens, an overlay on narrow screens
- `/`: a placeholder home page
- `/login`: username and password. Bad credentials show "Invalid username or password." Any other failure shows the HTTP status code
- `/register`: username (3 to 15 characters), password (at least 6), and confirm password. After registering, the app logs in automatically. `409` shows "The username '...' is already taken."
- A "Not found" page for any route that does not exist
- **Session**: on start, the app calls `GET /api/auth/me` once. Every page except login, register and not found requires a signed-in user; opening one without a session redirects to `/login?returnUrl=...`, and after login the app returns to that page. Opening `/login` or `/register` while signed in goes to the return page or `/`
- **Sign out**: calls `POST /api/auth/logout` and goes to `/login`
- **Expired session**: when any API call outside `api/auth/` returns `401`, the app marks the user as signed out and redirects to `/login`
- Installable as a PWA (manifest, icons, a service worker that caches the app files in the published build)

Implementation: `CookieAuthenticationStateProvider` and `SessionExpiredHandler` in `Web/Features/Auth/`; see [architecture.md](./architecture.md#frontend-authentication). The pages to build are listed in [roadmap.md](./roadmap.md#what-the-frontend-has-to-cover).

---

## Habits (`/api/habits`)

General-purpose habit tracking. Supports binary (did/didn't) and quantified (how much) habits. No reminders stored in DB — overdue habits surfaced in UI.

**Entities:**
- `Habit` — `Id (private set)`, `Name`, `Description?`, `TrackingType`, `TargetValue?`, `TargetUnit?`, `IsActive`, `CreatedAt`
- `HabitEntry` — `Id (private set)`, `HabitId`, `CompletedAt (DateOnly)`, `ActualValue?`, `Notes?`
- `TrackingType` enum — `Binary`, `Quantified`. It is in `Contracts`, because the DTOs use it. In JSON it is a number (`0` = `Binary`, `1` = `Quantified`); in the database it is stored as a string

**EF Constraints:**
- `Habit.Name` — required, max 25 chars, stored as string enum for `TrackingType`
- `HabitEntry` — unique index on `(HabitId, CompletedAt)` — one entry per habit per day
- Cascade delete: deleting a habit deletes all its entries

**Endpoints:**
| Method | Route | Auth | Description |
|---|---|---|---|
| GET | `/api/habits` | Yes | List active habits (`?includeInactive=true` for all) |
| GET | `/api/habits/{id}` | Yes | Get single habit |
| POST | `/api/habits` | Yes | Create habit |
| PUT | `/api/habits/{id}` | Yes | Update habit (TrackingType cannot be changed) |
| DELETE | `/api/habits/{id}` | Yes | Delete habit + all entries (cascade) |
| POST | `/api/habits/{id}/entries` | Yes | Log a completion for a date |
| DELETE | `/api/habits/{id}/entries/{entryId}` | Yes | Remove a log entry |
| GET | `/api/habits/{id}/entries` | Yes | List entries (`?from=&to=` date filters) |
| GET | `/api/habits/{id}/stats` | Yes | Stats: streak, completion rates, total (`?today=YYYY-MM-DD` sets the reference date) |

**Statistics (computed on the fly):**

"Today" is the `today` query parameter when given, otherwise the server's UTC date. A client should always send the user's local date, so streaks and rates match the date it logs entries under.

- `TotalCompletions` — count of all entries
- `CurrentStreak` — consecutive days up to today (if today logged) or yesterday
- `LongestStreak` — longest consecutive run ever
- `CompletionRateLast7Days` — % of last 7 days completed, as a number from 0 to 100 (one decimal)
- `CompletionRateLast30Days` — % of last 30 days completed, same scale
- `CompletedToday` — boolean

**Migrations applied:**
- `InitialCreate` — empty initial migration
- `AddUsers` — users table
- `AddHabits` — habits + habit_entries tables with unique index
