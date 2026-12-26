# Planned Features & Roadmap

## Priority Order (as discussed)

1. **Habits** ✅ — done
2. **Frontend (Blazor)** ✅ — done 2026-12-22 for the implemented features; see [Status](#status) below
3. **Habits month view and visual theme** ✅ — done 2026-12-22; see [Habits month view](#habits-month-view) below
4. **Before go-live** ✅ — done 2026-12-22: 60-day session, password change, JSON export and import by period, week streaks and goal rates, filling in the week on the dashboard, habit order, a dot for entries with notes (see [features.md](./features.md))
5. **To-do** ✅ — done 2026-12-22: to-dos with priorities, deadlines chosen as a period, archive with automatic deletion after 7 days, reminders on the dashboard, in the export and import (see [features.md](./features.md#to-dos-apitodos))
6. **Workouts** ✅ — done 2026-12-22: workout types with kind and muscle groups, a workout log with statistics by period and type, a habit filled in from the workouts, in the export and import (see [features.md](./features.md#workouts-apiworkouts))
7. **Body log** ✅ — done 2026-12-23: measures defined by the user (name, unit, goal direction, target), measurements on any date, an overview with cards, a page per measure with statistics, chart and history, in the export and import (see [features.md](./features.md#body-log-apibody))
8. **Deployment to Azure** — next; see [Deployment to Azure](#deployment-to-azure) below
9. **Tests** ✅ — done 2026-12-23: `tests/TheEverythingApp.Tests` (NUnit) with unit tests of the week rules, the month and year view, deadlines, date ranges and the body log texts; service tests against PostgreSQL in Docker (Testcontainers); API tests (`WebApplicationFactory`); a global exception handler and `RuleViolationException`. `backend.yml` runs them since 2026-12-24
10. **Birthdays** ✅ — done 2026-12-24: name, day and month, optional year and notes; a page sorted by the next birthday with the age; a notice on the dashboard for today and the next 3 days; 29 February on 28 February in years that are not leap years; in the export and import (see [features.md](./features.md#birthdays-apibirthdays))
11. **Next slice** — see [Ideas for the next slice](#ideas-for-the-next-slice) below

## Frontend (Blazor)

On 2026-12-01 the owner decided to build the frontend with Blazor and removed the React + TypeScript client in `client/`. The design below was decided the same day.

### Status

| Step | State |
|---|---|
| `TheEverythingApp.Contracts` with the DTOs | Done 2026-12-07 |
| `TheEverythingApp.Web` project: PWA files, MudBlazor, an app bar layout and a placeholder home page, served by the WebAPI | Done 2026-12-21 |
| Auth: login and register pages, session restore through `GET /api/auth/me`, redirect to login, sign out, navigation drawer | Done 2026-12-22 |
| Habits pages: list with today toggle, details with history, create, edit, delete, log entry dialog | Done 2026-12-22 |
| Remove the CORS policy and `Cors:AllowedOrigin` | Done 2026-12-22 |

### Requirements it is based on

- One user, on a laptop and on an iPhone
- A Web API is wanted in any case, so it can also be used by scripts or other clients
- Hosted on Azure with the default Azure host names; no custom domain
- Low cost: scale to zero is preferred over an always-running replica

### Decisions

| Decision | Choice |
|---|---|
| Hosting model | Blazor WebAssembly standalone, installable as a PWA (service worker caches the app files) |
| Hosting | One Azure Container App. The Web API serves the Blazor WebAssembly files as static files next to `/api`. Scale to zero. No Static Web Apps, no custom domain |
| Auth | The existing httpOnly `jwt` cookie flow, unchanged. The UI and the API are on the same origin, so the cookie is first-party and CORS is not needed |
| DTO types | The `TheEverythingApp.Contracts` project (done 2026-12-07) holds the request and response records and `TrackingType`. `TheEverythingApp.Web` references it. The entities stay in `Application` and out of the browser |
| Projects | `src/TheEverythingApp.Web`, a Blazor WebAssembly project in `TheEverythingApp.slnx` (done 2026-12-21). `backend.yml` builds the whole solution, so CI builds it without workflow changes |
| UI component library | MudBlazor (Material Design). Its built-in charts are used first; a separate chart library is added only for a page that needs more |

### Why

- **WebAssembly over Interactive Server.** iOS suspends background tabs and closes their WebSocket, so an Interactive Server app would show the "reconnecting" overlay nearly every time the app is reopened on the iPhone, and a cold container after scale to zero makes that longer. WebAssembly runs the UI on the device; only data calls need the network. `DateTime.Now` in WebAssembly is the device's local time, which the habit dates need. The combined WebAssembly/Auto render mode was rejected as too complex
- **One Container App over Static Web Apps + Container Apps.** Without a custom domain, `*.azurestaticapps.net` and `*.azurecontainerapps.io` are different sites. Safari blocks all cross-site cookies by default, so the `jwt` cookie would not be sent. The alternatives were the Static Web Apps Standard plan (linked backend, paid) or keeping the token in JavaScript storage
- **MudBlazor.** It has every component the planned pages need (layout with app bar and drawer, dialogs, snackbars, date pickers, data grid, basic charts) and built-in dark mode, works with touch and mouse, and is written almost entirely in C#. It is the most widely used Blazor component library, so documentation and examples are easy to find. Radzen Blazor (stronger charts and data grid, less polished on mobile), Fluent UI Blazor (desktop look, fewer components) and the template's plain Bootstrap (every component built by hand) were considered
- **PWA.** The service worker serves the cached app files, so the UI opens at once even while the container is starting after scale to zero; only the first API call waits. On the iPhone it is installed with Safari → Share → Add to Home Screen

### Consequences to handle during implementation

- Done: the WebAPI project references the Blazor project and serves its files, with a fallback to `index.html` for client-side routes. Unknown `/api/...` routes return `404`, not `index.html` (see [architecture.md](./architecture.md#how-the-webapi-serves-it))
- Done: the CORS policy and `Cors:AllowedOrigin` were removed with the owner's approval (2026-12-22)
- Done: local dev runs only the API on the `https` launch profile; it serves the UI and the API on `https://localhost:7126`
- An installed iPhone PWA has its own cookie storage, separate from Safari, so the user logs in once inside the installed app
- Done: the packages `Microsoft.AspNetCore.Components.WebAssembly`, `Microsoft.AspNetCore.Components.WebAssembly.Server` and `MudBlazor` were added with the owner's approval (2026-12-21). `Microsoft.AspNetCore.Components.Authorization` followed for the auth step (2026-12-22). Further packages need approval as well

### Open frontend items

Everything the removed React client had is built, plus what the API supported but React did not (see [features.md](./features.md#frontend)). Still open:

- Nothing. The page title in the top bar is done: the top bar shows breadcrumbs for the current page

## Habits month view

Decided 2026-12-22. The owner tracks habits in an Excel file: one tab per month, one row per day, one column per habit, and after every 7 day rows a summary row that is green or red. The app gets the same view. Starting fresh on 2027-01-01; no import of the Excel history.

### Status

| Step | State |
|---|---|
| 1. Backend: goal direction, weekly goal days, labels on entries, migration `AddHabitGoalsAndLabels`, `GET /api/habits/entries`, `GET .../labels`, `PUT .../entries/{entryId}`; goal and label fields in the habit and entry dialogs | Done 2026-12-22 (migration applied to the owner's database) |
| 2. Month page `/habits/month`: one table per month with week summary rows, ‹ › navigation, cell editing, colored summary row | Done 2026-12-22 (see [features.md](./features.md#habits-pages)) |
| 3. Visual theme for the whole app: palette, dark mode following the device, system font, flat top bar and drawer (see [conventions.md](./conventions.md#frontend)) | Done 2026-12-22 |

### Goal types (from the owner's habits)

| Example | Type | Entry per day | Weekly summary | Green when |
|---|---|---|---|---|
| Calories | Quantified, at most 2,200 | Number | Average per day | Average ≤ target |
| Steps | Quantified, at least 10,000 | Number | Average per day | Average ≥ target |
| Training | Binary with labels, at least 4 days | Labels such as "Push", "Legs" | Days done, "4/7" | Days ≥ goal |
| Supplements | Binary with labels, at least 5 days | Several labels per day | Days done, "5/7" | Days ≥ goal |

Average and total are enough for now; no "number of days reaching a daily goal" type.

### Rules

- A month page shows the days 1 to the end of the month (changed 2026-12-22, owner's request; before, a week belonged to the month of its Monday, so December 2026 started on 2026-12-07). Weeks run Monday to Sunday, so the first and last week of a month can be shorter
- A week split between two months is judged as the whole Monday to Sunday week, in both months, with the same result. Example: the week of Monday 2026-12-28 is shown in December (28 to 31) and in January (1 to 3), and both summary rows are for all 7 days. The goal is not scaled to the days shown, so the summary rows agree with the week streaks
- Binary (changed 2026-12-22): each day is done (✓), not done (✗), or not filled in yet; both ✓ and ✗ are stored entries (`HabitEntry.IsDone`). The summary is the number of days done out of 7. A finished week with days not filled in shows how many are missing, like Quantified, unless the result is already certain
- Quantified: the summary of a week is shown only when all 7 days have a value. Until then it shows how many days are missing. A day with nothing to report is entered as 0
- The current week is neutral (no color). A Binary habit gets its color early when the days not filled in can no longer change the result: "at least" is green once the goal is reached and red once too many days are ✗; "at most" is red once the limit is exceeded and green once enough days are ✗
- Finished weeks are green or red. A habit without a goal shows the summary without a color
- The page has ‹ › buttons for the previous and next month. The month is one table with a summary row after each week, so the habit names stay visible while scrolling. On the iPhone the table scrolls sideways with the day column fixed; the owner has 5 to 10 habits
- The current Habits list page stays for creating, editing and deleting habits and for the streak statistics, unless the owner decides otherwise when the month page exists

## Deployment to Azure

Agreed with the owner on 2026-12-22. The hosting decisions are in [Frontend (Blazor)](#frontend-blazor) and [Decisions Made](#decisions-made).

1. Prepare the app for the internet:
   - Close registration: allow `POST /api/auth/register` only while no user exists (auth change: needs approval when it is built)
   - Forwarded headers: Container Apps ends HTTPS before the app, so the app must accept `X-Forwarded-Proto`, or the HTTPS redirect and the `Secure` cookie can fail
   - The JWT signing key and the connection string come from Azure secrets, never from `appsettings`
   - A global exception handler (also under [Infrastructure Planned](#infrastructure-planned))
   - Squash the migrations into one new `InitialCreate` before the first deployment, and recreate the local database (owner's decision 2026-12-22: there is no live database yet, so the history protects nothing). After go-live every schema change is a new migration again
2. A `Dockerfile` for the WebAPI (it includes the Blazor files), tested locally
3. Azure resources: resource group, Container Apps environment and Container App (scale to zero), image registry, PostgreSQL. Open decisions for the owner: the subscription, the database (recommended: Azure Database for PostgreSQL Flexible Server, Burstable B1ms), the registry (Azure Container Registry Basic or GitHub Container Registry), the region
4. Migrations run as a step of each deployment
5. GitHub Actions: build the image, push it, deploy (changes to `.github/workflows/` need approval)

## Ideas for the next slice

Recorded 2026-12-22; the owner chose to do them after the items above.

- **New feature domains** from the list below (Body Log and Birthdays are done). On 2026-12-23 the owner named Utility Bills and Birthdays as the ones missing most; Utility Bills is next, after the owner answers the open questions in [Utility Bills](#utility-bills). Supplements overlaps with a Binary habit with labels (the owner tracks supplements that way); decide whether it is still needed and how it would differ
- Done 2026-12-23: charts on the habit details page, and notes on done or not done days (press and hold a cell, or Edit in the history); see [features.md](./features.md#habits-pages)

## Planned Feature Domains

All follow the same slice pattern as Habits.

---

### Utility Bills
Track monthly bills by type (electricity, water, gas, internet, etc.).

**Data model sketch:**
- `UtilityType` — name (e.g. "Electricity"), unit (e.g. "kWh"), optional icon/color
- `UtilityBill` — UtilityTypeId, Year, Month, Amount, IsPaid, PaidAt?, Notes?
- One bill per type per month (unique index on `UtilityTypeId + Year + Month`)

**Key behaviors:**
- Mark a month as paid / unpaid
- Overview: current month status across all types at a glance
- History: all bills for a given type over time
- PDF receipts: upload to Azure Blob Storage, save URL reference in DB

**Open questions for the owner** (asked 2026-12-24, before building it):
1. Only the amount per bill, or the consumption as well (meter reading or kWh)? The unit in the sketch is only useful with consumption
2. Due dates with reminders on the dashboard, like to-dos, or only paid or not paid per month?
3. Are all bills monthly, or are some every two months, quarterly or yearly? "One bill per type per month" does not fit those
4. PDF receipts: leave them out of the first version (Blob Storage exists only after the deployment), or store them in PostgreSQL?
5. Euro only?

---

### Birthdays
Done 2026-12-24, see [features.md](./features.md#birthdays-apibirthdays). Built as the sketch, with these changes: no `IsActive` (a birthday that is no longer wanted is deleted); the dashboard shows a notice for today and the next 3 days instead of a 14-day list (owner's request 2026-12-24); names do not have to be unique.

---

### Goals
Annual goals set at the start of the year, progress tracked on the 1st of each month.

**Data model sketch:**
- `Goal` — Title, Description?, Year, TargetValue, Unit (e.g. "books", "kg", "%"), IsCompleted
- `GoalProgress` — GoalId, RecordedAt (DateOnly, expected = 1st of month), CurrentValue, Notes?

**Key behaviors:**
- Create goals for a given year
- Log monthly progress entries
- Progress visualization: value over time toward target
- Mark goal as completed
- Warn if a monthly check-in is missing (computed, not stored)

---

### Body Log
Done 2026-12-23, see [features.md](./features.md#body-log-apibody). Built as the sketch, with these changes: the entities are `BodyMeasure` and `BodyMeasurement`; a measure has a goal direction and an optional target; several measures are logged at once for one date; the overview shows the time since the last measurement instead of expecting a fixed schedule.

---

### Supplements
Track daily supplement intake.

**Data model sketch:**
- `Supplement` — Name, Dosage (e.g. "500mg"), Notes?, IsActive
- `SupplementEntry` — SupplementId, TakenAt (DateOnly), Notes?

**Key behaviors:**
- Define supplements with dosage
- Log daily intake (one entry per supplement per day)
- Dashboard: which supplements were/weren't taken today
- Simple history view

---

### Reading List
Track books — want to read, currently reading, finished.

**Data model sketch:**
- `Book` — Title, Author?, Status (`WantToRead | Reading | Finished`), StartedAt?, FinishedAt?, Rating (1–5, nullable), Notes?

**Key behaviors:**
- Add books to backlog
- Update status and dates as you progress
- Rating + notes on completion
- Simple list views filtered by status


## Infrastructure Planned

- **Azure Blob Storage** — for PDF uploads (utility bills)
  - Pattern: API receives upload → streams to Blob → saves URL reference in DB
  - Or: frontend requests SAS URL from API → uploads directly from browser
- **Frontend hosting** — the Blazor WebAssembly files are served by the API's Container App (see [Frontend (Blazor)](#frontend-blazor)); no separate frontend hosting
- **CI/CD expansion** — Docker build + push to ACR + deploy to Container Apps (not started; `backend.yml` only restores, builds and runs the tests)
- **Staging environment** — a second Container App (it contains both the API and the frontend)

## Decisions Made

| Decision | Choice | Reason |
|---|---|---|
| Auth | Simple JWT, single user | Personal app, no complexity needed |
| Token storage | httpOnly `jwt` cookie (`Secure`, `SameSite=Strict`) | Not readable from JavaScript; no token handling in the client; session survives a page reload |
| Frontend framework | Blazor, replacing React + TypeScript (2026-12-01) | Owner's decision |
| Blazor hosting model | WebAssembly standalone, as a PWA | Works on the iPhone without a live connection; see [Frontend (Blazor)](#frontend-blazor) |
| Frontend hosting | Served by the API's Container App, same origin | No custom domain; Safari blocks cross-site cookies; no CORS needed |
| Frontend DTO types | Shared contracts project | Client and API use the same records; entities stay out of the browser |
| UI component library | MudBlazor | Covers all planned components, works on phone and laptop, largest Blazor community |
| Reminders | Not stored in DB | UI shows overdue badges, no push notifications. For to-dos: the dashboard lists those overdue or due within 3 days |
| To-do deadlines | Chosen as a period (in 1, 2 or 3 days, end of this or next week, end of month, quarter or year); the date is computed in the browser and stored | Owner's request 2026-12-22: quicker than a date picker. No custom date |
| Archived to-dos | Deleted 7 days after they were archived, when a to-do list is read | Owner's request 2026-12-22, to keep the To-do page short. No background job, because the app scales to zero |
| To-dos in the export | Always all, archived included; the period applies only to habit entries; matched by title and creation time on import | Owner's decision 2026-12-22 |
| Workouts | A separate feature (Training in the sidebar) with workout types; no sets, repetitions or weights; kinds Strength, Cardio, Mobility; a fixed list of 12 muscle groups | Owner's decision 2026-12-22. Before, training was a Binary habit with labels; old data is not converted |
| Habit linked to workouts | At most one Binary habit, set on create, always first, not reorderable, no entries of its own: a day with a workout is done, a past day without one is not done | Owner's decision 2026-12-22, so the habit lists still show training |
| Split weeks in the month view | Judged as the whole Monday to Sunday week, shown in both months | Owner's decision 2026-12-22. A goal scaled to the days shown (4 × 3/7) would be rounded arbitrarily and disagree with the week streaks |
| Year view | One row per month; weeks on track for habits with a weekly goal, a week counting in the month of its Thursday; average per day for amounts | Owner's decision 2026-12-22 |
| Test framework | NUnit, one test project for unit, database and API tests | Owner's decision 2026-12-23: the owner uses NUnit at work |
| Birthdays | The next birthday and the age are computed in the browser from the user's local date (`BirthdayCalendar` in `Contracts`); the API stores only day, month and the optional year. 29 February is shown on 28 February in years that are not leap years. The dashboard notice covers today and the next 3 days | Owner's decisions 2026-12-24 |
| Body log | A separate feature (Body in the sidebar), not a habit type; measures created by the user, no fixed body parts; one measurement per measure and day; statistics from the measurements, not per day or week | Owner's decision 2026-12-23: measurements come every week or every few weeks, and there is no daily goal or streak |
| Workouts page period | This year by default; other periods can be chosen | Owner's decision 2026-12-22 |
| Charts | Drawn as SVG by `HabitCharts.razor`, not with `MudChart` | Decided 2026-12-23. The MudBlazor 9 chart API cannot color single points by the day's result or draw a dashed target line; the component is about 300 lines and needs no package |
| Notes on ✓ and ✗ days | Press and hold (500 ms) or right-click a cell opens the entry dialog; a tap still changes the cell at once | Owner's request 2026-12-23. The time is measured between `pointerdown` and `click`, because iPhone Safari sends no `contextmenu` event |
| Deleting a workout type | Not allowed while it has workouts; set it inactive instead | Keeps the history and the statistics |
| Stats | Computed on the fly | Single user, max ~1500 entries per habit, Postgres handles it trivially |
| TrackingType immutable after creation | Yes | Changing it would invalidate existing entries |
| ORM | EF Core | Migration story is worth it; Dapper available as escape hatch via `FromSqlRaw` |
| OpenAPI UI | Scalar | Built-in .NET OpenAPI + Scalar; no Swashbuckle |
| Backend hosting | Azure Container Apps | Scales to zero, cheap, simple Docker deployment |
| Image registry | Azure Container Registry | Native ACR + Container Apps integration |
