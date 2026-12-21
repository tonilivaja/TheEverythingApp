# Planned Features & Roadmap

## Priority Order (as discussed)

1. **Habits** ✅ — done
2. **Frontend (Blazor)** — in progress. The project and the app shell exist; see [Status](#status) below
3. **Tests** — unit + integration test projects (tests/ folder, empty)

## Frontend (Blazor)

On 2026-12-01 the owner decided to build the frontend with Blazor and removed the React + TypeScript client in `client/`. The design below was decided the same day.

### Status

| Step | State |
|---|---|
| `TheEverythingApp.Contracts` with the DTOs | Done 2026-12-07 |
| `TheEverythingApp.Web` project: PWA files, MudBlazor, an app bar layout and a placeholder home page, served by the WebAPI | Done 2026-12-21 |
| Auth: login and register pages, session restore through `GET /api/auth/me`, redirect to login, sign out, navigation drawer | Not started |
| Habits page | Not started |
| Remove the CORS policy and `Cors:AllowedOrigin` | Not started; needs the owner's approval |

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
- The CORS policy and `Cors:AllowedOrigin` are no longer needed (they still point at `http://localhost:5173`). Removing them is an auth/CORS change and needs the owner's approval
- Done: local dev runs only the API on the `https` launch profile; it serves the UI and the API on `https://localhost:7126`
- An installed iPhone PWA has its own cookie storage, separate from Safari, so the user logs in once inside the installed app
- Done: the packages `Microsoft.AspNetCore.Components.WebAssembly`, `Microsoft.AspNetCore.Components.WebAssembly.Server` and `MudBlazor` were added with the owner's approval (2026-12-21). Further packages, such as `Microsoft.AspNetCore.Components.Authorization` for the auth step, need approval as well

### What the frontend has to cover

The removed React client had these, and the Blazor frontend should have them as well:

- Login, register (with a confirm-password field, automatic login after registering, and an "already taken" message on `409`), sign out
- Restoring the session on load through `GET /api/auth/me`, and redirecting to the login page when there is no session
- An app shell with a top bar (page title, username, sign out) and a navigation drawer
- Habits page: list of active habits with a done-today toggle, a create dialog (target value and unit appear for Quantified habits), and a stats panel with totals, streaks and completion rates. All dates are the user's local date

Not built in the React client either, but supported by the API: editing and deleting a habit, showing inactive habits, entry history, and entering `ActualValue` and notes when logging an entry.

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
Track body measurements over time. Fully flexible — user defines which metrics to track and their units.

**Data model sketch:**
- `BodyMetric` — Name (e.g. "Weight", "Waist"), Unit (e.g. "kg", "cm"), IsActive
- `BodyEntry` — BodyMetricId, MeasuredAt (DateOnly), Value (decimal)

**Key behaviors:**
- Define any metric with any unit
- Log measurements per metric — intended weekly (e.g. every Monday), not daily
- One entry per metric per day (unique index — prevents accidental duplicates, doesn't enforce weekly schedule)
- Stats: latest value, min/max/avg over a period, trend over time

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

---

### To-Do
Simple task list. No projects, no priorities, no due dates for now — just tasks to complete.

**Data model sketch:**
- `TodoItem` — Title, DueDate? (DateOnly), IsCompleted, CompletedAt?, CreatedAt

**Key behaviors:**
- Add, complete, delete tasks
- Optional due date — no enforcement, just a reference
- View open tasks and completed history
- Keep it simple — no subtasks, no labels, no recurring tasks (for now)

## Infrastructure Planned

- **Azure Blob Storage** — for PDF uploads (utility bills)
  - Pattern: API receives upload → streams to Blob → saves URL reference in DB
  - Or: frontend requests SAS URL from API → uploads directly from browser
- **Frontend hosting** — the Blazor WebAssembly files are served by the API's Container App (see [Frontend (Blazor)](#frontend-blazor)); no separate frontend hosting
- **CI/CD expansion** — Docker build + push to ACR + deploy to Container Apps (not started; `backend.yml` only restores and builds)
- **Tests**:
  - Unit tests: `tests/TheEverythingApp.UnitTests/`
  - Integration tests: `tests/TheEverythingApp.IntegrationTests/` — Testcontainers (PostgreSQL), real DB, `WebApplicationFactory`
- **Global exception handler** — middleware to catch unhandled exceptions and return consistent error responses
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
| Reminders | Not stored in DB | UI shows overdue badges, no push notifications |
| Stats | Computed on the fly | Single user, max ~1500 entries per habit, Postgres handles it trivially |
| TrackingType immutable after creation | Yes | Changing it would invalidate existing entries |
| ORM | EF Core | Migration story is worth it; Dapper available as escape hatch via `FromSqlRaw` |
| OpenAPI UI | Scalar | Built-in .NET OpenAPI + Scalar; no Swashbuckle |
| Backend hosting | Azure Container Apps | Scales to zero, cheap, simple Docker deployment |
| Image registry | Azure Container Registry | Native ACR + Container Apps integration |
