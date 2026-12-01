# Planned Features & Roadmap

## Priority Order (as discussed)

1. **Habits** ✅ — done
2. **Frontend (Blazor)** — not started. The React client was removed; the open decisions are listed below
3. **Tests** — unit + integration test projects (tests/ folder, empty)

## Frontend (Blazor)

On 2026-12-01 the owner decided to build the frontend with Blazor and removed the React + TypeScript client in `client/`. Nothing of the Blazor frontend exists yet.

### Open decisions

| Decision | Options | What it affects |
|---|---|---|
| Hosting model | Blazor WebAssembly standalone; Blazor Web App with Server interactivity; Blazor Web App with WebAssembly or Auto interactivity | See below |
| UI component library | For example MudBlazor, Fluent UI Blazor, or the Bootstrap styling from the template | Look of the app; a package needs the owner's approval |
| How the frontend gets the DTO types | Reference the `Application` project; move the DTOs into a separate contracts project; or copy them by hand | Whether request and response types can get out of sync with the API. `Application` also contains the entities, which a WebAssembly client would then ship |
| Project name and location | A new project under `src/`, added to `TheEverythingApp.slnx` | `backend.yml` builds the whole solution, so a project in the solution is built by CI without changes to the workflow |

What the hosting model decides:

- **Auth.** With WebAssembly the browser calls the API, and it sends the httpOnly `jwt` cookie when each request is created with `BrowserRequestCredentials.Include`. With Server interactivity the components run on the server, so an `HttpClient` call to the API does not carry the browser's cookie, and the auth flow has to be designed differently (for example, components call the `Application` services directly and the Blazor app does its own cookie authentication)
- **Whether the UI uses the Web API at all.** With Server interactivity the components can call the services without HTTP
- **CORS.** Needed only when the browser calls the API on a different origin. `Cors:AllowedOrigin` still points at `http://localhost:5173`, the removed Vite dev server
- **Hosting.** Standalone WebAssembly is static files and can go to Azure Static Web Apps. A Blazor Web App is an ASP.NET Core app and runs on Azure Container Apps like the API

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
- **Frontend hosting** — depends on the Blazor hosting model (see [Frontend (Blazor)](#frontend-blazor)). Whatever is chosen, the `SameSite=Strict` `jwt` cookie only works when the frontend and the API are on the same site
- **CI/CD expansion** — Docker build + push to ACR + deploy to Container Apps (not started; `backend.yml` only restores and builds)
- **Tests**:
  - Unit tests: `tests/TheEverythingApp.UnitTests/`
  - Integration tests: `tests/TheEverythingApp.IntegrationTests/` — Testcontainers (PostgreSQL), real DB, `WebApplicationFactory`
- **Global exception handler** — middleware to catch unhandled exceptions and return consistent error responses
- **Staging environment** — second Container App, plus a staging environment for the frontend once its hosting is chosen

## Decisions Made

| Decision | Choice | Reason |
|---|---|---|
| Auth | Simple JWT, single user | Personal app, no complexity needed |
| Token storage | httpOnly `jwt` cookie (`Secure`, `SameSite=Strict`) | Not readable from JavaScript; no token handling in the client; session survives a page reload |
| Frontend framework | Blazor, replacing React + TypeScript (2026-12-01) | Owner's decision; the hosting model and UI component library are still open |
| Reminders | Not stored in DB | UI shows overdue badges, no push notifications |
| Stats | Computed on the fly | Single user, max ~1500 entries per habit, Postgres handles it trivially |
| TrackingType immutable after creation | Yes | Changing it would invalidate existing entries |
| ORM | EF Core | Migration story is worth it; Dapper available as escape hatch via `FromSqlRaw` |
| OpenAPI UI | Scalar | Built-in .NET OpenAPI + Scalar; no Swashbuckle |
| Backend hosting | Azure Container Apps | Scales to zero, cheap, simple Docker deployment |
| Image registry | Azure Container Registry | Native ACR + Container Apps integration |
