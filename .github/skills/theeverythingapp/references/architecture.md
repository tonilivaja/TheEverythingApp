# Architecture & Project Structure

## Solution Structure

```
TheEverythingApp/
├── TheEverythingApp.slnx
├── .editorconfig                # CRLF, final newline, C# style rules (all at suggestion level)
├── Directory.Build.props        # Shared project settings: net10.0, nullable, implicit usings
├── Directory.Packages.props     # All NuGet package versions (central package management)
├── nuget.config                 # Package source: company Artifactory proxy of nuget.org
├── .github/
│   ├── workflows/
│   │   └── backend.yml          # CI: restore + build + test on push/PR to main
│   └── skills/
│       └── theeverythingapp/    # This skill
├── docker/
│   └── docker-compose.yml       # Local PostgreSQL container
├── src/
│   ├── TheEverythingApp.Contracts/      # Request/response DTOs and the enums they use
│   ├── TheEverythingApp.Application/    # Business logic, entities, interfaces
│   ├── TheEverythingApp.Infrastructure/ # EF Core, services, JWT, BCrypt
│   ├── TheEverythingApp.Web/            # Blazor WebAssembly frontend (PWA), runs in the browser
│   └── TheEverythingApp.WebAPI/         # Controllers, Program.cs, HTTP layer; also serves the Web files
└── tests/
    └── TheEverythingApp.Tests/      # NUnit: unit tests; Integration/ has service tests (PostgreSQL in Docker) and API tests
```

## Project References

```
WebAPI → Application
WebAPI → Infrastructure
WebAPI → Web
Infrastructure → Application
Application → Contracts
Web → Contracts
Contracts → (nothing)
Tests → Contracts, Web, Infrastructure, WebAPI
```

`Infrastructure` and `WebAPI` use `Contracts` through their reference to `Application` (project references are transitive in SDK-style projects).

`WebAPI → Web` is not a code dependency: the WebAPI uses no type from `Web`. The reference makes the build include the Web files as static web assets of the WebAPI, and `dotnet publish` of the WebAPI copies them to its `wwwroot/`. `Web` must not reference `Application` or `Infrastructure`, because everything in `Web` is downloaded to the browser.

`Contracts` and `Application` have zero external NuGet dependencies. They only reference the .NET base class library. `Contracts` must stay that way, because `Web` references it and everything in it runs in the browser.

## Layer Responsibilities

| Layer | Responsibility |
|---|---|
| `Contracts` | Request and response records sent over HTTP, with their validation annotations, and the enums they use (`TrackingType`, `GoalDirection`). `Contracts/Common/` has validation attributes the records share (`ItemMaxLengthAttribute`). `HabitWeek` has the weekly goal rules and `BirthdayCalendar` the birthday date rules that the API and the client both use |
| `Application` | Entities, internal records such as `LoginResult`, service interfaces, config models |
| `Infrastructure` | Service implementations, EF Core DbContext, migrations, EF configs, JWT, BCrypt |
| `WebAPI` | Controllers, Program.cs, middleware config, HTTP concern only. Serves the `Web` files |
| `Web` | Blazor WebAssembly UI: pages, layout, calls to the API with the `Contracts` records |

## Folder Convention — Vertical Slices + Common

Each layer uses this structure:
```
Features/
  Auth/        ← all auth-related code
  Habits/      ← all habits-related code
  ...
Common/        ← shared cross-cutting concerns
```

## Key Packages

Versions are managed centrally in `Directory.Packages.props` in the repository root. Project files list `<PackageReference Include="..." />` without a `Version` attribute. The versions below are a copy for reference; `Directory.Packages.props` is authoritative.

Packages are restored from the company Artifactory proxy of nuget.org, configured in `nuget.config` in the repository root. The company network blocks `api.nuget.org`, so nuget.org itself cannot be used as a source locally. GitHub runners cannot reach Artifactory, so `backend.yml` restores from nuget.org with `dotnet restore --source https://api.nuget.org/v3/index.json`, which replaces the sources from `nuget.config` for that command.

`nuget.config` clears both `packageSources` and `packageSourceMapping`. NuGet merges the repo file with the user-level `%APPDATA%\NuGet\NuGet.Config`. The owner's user-level file maps every package (`*`) to internal company feeds. Without the second `<clear />`, that mapping still applies after the sources are cleared, no source is left for any package, and restore fails with `NU1100`.

### Infrastructure
- `Microsoft.EntityFrameworkCore` 10.0.12
- `Npgsql.EntityFrameworkCore.PostgreSQL` 10.0.3
- `BCrypt.Net-Next` 4.2.0
- `Microsoft.IdentityModel.JsonWebTokens` 8.23.0

### WebAPI
- `Microsoft.AspNetCore.Authentication.JwtBearer` 10.0.12
- `Microsoft.AspNetCore.OpenApi` 10.0.12
- `Scalar.AspNetCore` 2.17.14
- `Microsoft.EntityFrameworkCore.Design` 10.0.12
- `Microsoft.AspNetCore.Components.WebAssembly.Server` 10.0.12 (only for `UseWebAssemblyDebugging`)

### Web
- `Microsoft.AspNetCore.Components.Authorization` 10.0.12
- `Microsoft.AspNetCore.Components.WebAssembly` 10.0.12
- `MudBlazor` 9.16.0

### Tests
- `NUnit` 5.0.0
- `NUnit3TestAdapter` 6.4.0
- `Microsoft.NET.Test.Sdk` 18.13.0
- `Testcontainers.PostgreSql` 4.17.0 — starts the test database in Docker. It also starts its helper container `testcontainers/ryuk`, which deletes the test containers when a test run is killed; the image comes from Docker Hub, which the company network blocks (see [commands.md](./commands.md#run-all-tests))
- `Microsoft.AspNetCore.Mvc.Testing` 10.0.12 — `WebApplicationFactory<Program>` for the API tests. `Program.cs` ends with `public partial class Program`, which also holds `ServerErrorMessage`

## Database

- **Engine**: PostgreSQL 17
- **Local**: Docker container `theeverythingapp-db`, port 5432, DB `theeverythingapp`, user `appuser`
- **ORM**: EF Core with `ApplyConfigurationsFromAssembly` — all entity configs live in `Infrastructure/Persistence/Configurations/`
- **Migrations**: Located in `Infrastructure/Migrations/`

## Authentication

- JWT, delivered in an httpOnly cookie named `jwt` — never in a response body and never in an `Authorization` header
- The JwtBearer handler is still used for validation; `OnMessageReceived` in `Program.cs` sets the token from `Request.Cookies["jwt"]`. Without the cookie it calls `ctx.NoResult()`, so a token sent as `Authorization: Bearer ...` is ignored (covered by `ApiTests.A_bearer_header_is_ignored`)
- Cookie options (set in `AuthController.SetJwtCookie`): `HttpOnly`, `Secure`, `SameSite=Strict`, expires after 60 days. The cookie lifetime is hard-coded and separate from `Jwt:ExpiryMinutes`; both are 60 days (86400 minutes) since 2026-12-22
- HMAC-SHA256 signing
- Token claims: `sub` (user ID), `unique_name` (username), `jti`
- Configured via `Jwt` section in appsettings
- All feature endpoints use `[Authorize]` attribute
- Public auth endpoints: `/api/auth/register`, `/api/auth/login`. `/api/auth/me`, `/api/auth/logout` and `/api/auth/change-password` carry `[Authorize]` on the action
- Controllers read the current user ID from `User.FindFirstValue(ClaimTypes.NameIdentifier)` (the `sub` claim, mapped on the way in)

### Token flow

`AuthService.LoginAsync` only verifies credentials and returns a `LoginResult(UserId, Username)`. The controller then calls `IJwtService.GenerateToken(loginResult)` and writes the cookie. `AuthService` does not depend on `IJwtService`, and `IJwtService` only creates tokens — validation is done by the JwtBearer handler.

## CORS

None. The Blazor frontend is served by the API from the same origin, so the browser does not need CORS. The `Frontend` policy and the `Cors:AllowedOrigin` setting, which allowed the Vite dev server of the removed React client (`http://localhost:5173`), were removed on 2026-12-22. A page on another origin cannot call the API with the cookie: the browser blocks reading the responses, and the `SameSite=Strict` cookie is not sent cross-site.

## Frontend

`TheEverythingApp.Web` is a Blazor WebAssembly standalone project (SDK `Microsoft.NET.Sdk.BlazorWebAssembly`), created from the `blazorwasm --pwa --empty` template. The design and the reasons for it are in [roadmap.md](./roadmap.md#frontend-blazor).

### How the WebAPI serves it

In `Program.cs`, after `UseAuthorization`:

1. `MapStaticAssets()` serves the Web files, including `_framework/` (the .NET runtime, the app's `.wasm` assemblies and `blazor.webassembly.js`). File names under `_framework/` contain a content hash, and `MapStaticAssets` serves the precompressed `.br`/`.gz` files when the browser accepts them
2. `MapControllers()` maps `/api/...`
3. `MapFallback("/api/{**path}", ...)` returns `404` for an unknown `/api/...` path
4. `MapFallbackToFile("index.html")` returns `index.html` for every other path without a file extension, so a client-side route such as `/habits` loads the app when it is opened directly

`UseBlazorFrameworkFiles()` is not used. It runs `/_framework` requests through a separate branch with `UseStaticFiles`, and when `MapStaticAssets` is also used, those requests fail with `500` ("The request reached the end of the pipeline without executing the endpoint"). `MapStaticAssets` already serves `_framework/`.

In Development, `UseWebAssemblyDebugging()` (from `Microsoft.AspNetCore.Components.WebAssembly.Server`) and the `inspectUri` in the WebAPI's `launchSettings.json` let Visual Studio and VS Code debug the client code.

### Structure

```
TheEverythingApp.Web/
├── Program.cs           # Culture (dd.MM.yyyy. dates), root components, HttpClient, auth services, AddMudServices()
├── App.razor            # Router with AuthorizeRouteView; unknown routes show Pages/NotFound.razor
├── _Imports.razor       # Also sets [Authorize] on every page
├── Common/
│   ├── ApiException.cs  # Failed API call with a message for the user; reads 400/409 bodies
│   ├── LocalDate.cs     # Today's local date and the yyyy-MM-dd query format
│   ├── DialogDefaults.cs
│   └── PageHeader.razor # Title row of every page: back link, title, subtitle, buttons
├── Features/
│   └── Auth/
│       ├── CookieAuthenticationStateProvider.cs # Signed-in user from /api/auth/me; login, register, logout
│       ├── SessionExpiredHandler.cs             # HttpClient handler: 401 outside api/auth/ signs the user out
│       ├── RedirectToLogin.razor                # Sends to /login?returnUrl=...
│       ├── AuthRedirect.cs                      # Accepts only in-app return URLs
│       ├── Login.razor                          # /login
│       └── Register.razor                       # /register
│   └── Habits/
│       ├── HabitsClient.cs        # All /api/habits calls; throws ApiException
│       ├── HabitsPage.razor       # /habits
│       ├── HabitsMonthPage.razor  # /habits/month: the month table
│       ├── MonthGrid.cs           # Month view rules: weeks of a month, week summaries and colors
│       ├── HabitsYearPage.razor   # /habits/year: one row per month
│       ├── YearGrid.cs            # Year view rules: weeks of a month (ISO), month results and totals
│       ├── HabitDetailsPage.razor # /habits/{id}
│       ├── HabitCharts.razor      # The charts on the details page (SVG, no chart package)
│       ├── PressTimer.cs          # Tells a tap on a day cell from a press and hold
│       ├── HabitDialog.razor      # Create and edit
│       ├── EntryDialog.razor      # Log, edit or delete an entry
│       ├── LabelsInput.razor      # Free-text labels with suggestions
│       ├── StatTile.razor         # One stat on the details page
│       ├── HabitActions.cs        # Delete confirmation; a tap on a day cell (month view and dashboard)
│       └── HabitText.cs           # Display formats: target, amount, date, percent
│   └── Settings/
│       ├── SettingsClient.cs      # Password change, import; the export URL
│       ├── SettingsPage.razor     # /settings: password, export, import
│       ├── DateRange.cs           # Period presets (this month, last year, custom...) and their dates
│       └── DateRangeSelect.razor  # The period select with From and To for Custom
│   └── Todos/
│       ├── TodosClient.cs            # All /api/todos calls; throws ApiException
│       ├── TodosPage.razor           # /todos: quick add, open to-dos by deadline, completed
│       ├── ArchivedTodosPage.razor   # /todos/archived: restore or delete
│       ├── TodoDialog.razor          # Create and edit
│       ├── TodoRow.razor             # One to-do in a list (To-do pages and dashboard)
│       ├── Deadline.cs               # Deadline presets (in 2 days, end of next week...) and their dates
│       ├── TodoActions.cs            # Delete confirmation, sort by priority
│       └── TodoText.cs               # Display formats: deadline as text, priority
│   ├── Birthdays/
│   │   ├── BirthdaysClient.cs        # All /api/birthdays calls; throws ApiException
│   │   ├── BirthdaysPage.razor       # /birthdays: all birthdays by the next one
│   │   ├── BirthdayDialog.razor      # Create and edit; shows the next birthday or the date problem
│   │   ├── BirthdayNotice.razor      # The dashboard notice: birthdays today and in the next 3 days
│   │   └── BirthdayText.cs           # Sort by the next birthday, the notice days, display formats, age
│   ├── Body/
│   │   ├── BodyClient.cs             # All /api/body calls; throws ApiException
│   │   ├── BodyPage.razor            # /body: one card per measure with latest value, change, small chart, target
│   │   ├── BodyMeasurePage.razor     # /body/{id}: stats, chart and history of one measure
│   │   ├── BodyMeasuresPage.razor    # /body/measures: the measures
│   │   ├── BodyChart.razor           # Measurements over time (SVG), full or compact
│   │   ├── BodyMeasureDialog.razor   # Create and edit a measure
│   │   ├── LogMeasurementsDialog.razor # Log one or more measures on one date
│   │   ├── MeasurementDialog.razor   # Change or delete one measurement
│   │   └── BodyText.cs               # Formats, change colors, time since, target progress
│   └── Workouts/
│       ├── WorkoutsClient.cs         # All /api/workouts calls; throws ApiException
│       ├── WorkoutsPage.razor        # /workouts: period and type filter, totals, breakdowns, the log
│       ├── WorkoutTypesPage.razor    # /workouts/types: the workout types
│       ├── WorkoutDialog.razor       # Log or edit a workout; can create a type
│       ├── WorkoutTypeDialog.razor   # Create and edit a workout type
│       └── WorkoutText.cs            # Display formats: muscle group, kind, duration
├── Layout/
│   ├── AppLogo.razor    # The logo: a check in a dark rounded square
│   ├── AppTheme.cs      # MudBlazor theme: light and dark palette, font, typography
│   └── MainLayout.razor # MudBlazor providers, sidebar, top bar with breadcrumbs, main content; dark mode follows the device
├── Pages/
│   ├── Home.razor       # "/", the dashboard: birthday notice, today, this week, to-dos due soon
│   └── NotFound.razor
└── wwwroot/
    ├── index.html                   # Loads MudBlazor CSS/JS and registers the service worker
    ├── css/app.css                  # Theme colors before Blazor starts, top bar and drawer, month table, loading indicator, error banner
    ├── manifest.webmanifest         # PWA name, icons, colors
    ├── icon-192.png, icon-512.png   # Template icons
    ├── service-worker.js            # Development: does nothing, so changes show on reload
    └── service-worker.published.js  # Published as service-worker.js: caches the app files
```

### Frontend authentication

The app cannot read the httpOnly `jwt` cookie, so it asks the API who is signed in.

- `CookieAuthenticationStateProvider` (registered as itself and as `AuthenticationStateProvider`) calls `GET /api/auth/me` once and caches the result. `200` gives a `ClaimsPrincipal` with `NameIdentifier` (id) and `Name` (username); `401` or a network error gives an anonymous user
- `LoginAsync` and `RegisterAsync` call the API and, on success, load `/api/auth/me` again and raise `NotifyAuthenticationStateChanged`. `RegisterAsync` logs in after registering, because register sets no cookie. `LogoutAsync` calls `POST /api/auth/logout` and sets the anonymous user, also when logout returns `401`
- `_Imports.razor` has `@attribute [Authorize]`, so every page requires a signed-in user. `Login`, `Register` and `NotFound` have `[AllowAnonymous]`
- `AuthorizeRouteView` in `App.razor` renders `RedirectToLogin` when the user is not signed in, and a progress indicator while `/api/auth/me` is loading. `AddCascadingAuthenticationState()` provides the state to `AuthorizeView` and to the `Task<AuthenticationState>` cascading parameter
- `SessionExpiredHandler` is part of the `HttpClient`. When a response outside `api/auth/` is `401`, it calls `MarkSignedOut()`, and `AuthorizeRouteView` redirects to the login page. It resolves the provider from `IServiceProvider` at that moment, because the provider itself depends on the same `HttpClient`
- `AuthRedirect.SafeReturnUrl` accepts only relative paths without a scheme, so `returnUrl` cannot send the user to another site

### HttpClient and the cookie

`HttpClient` is registered with the app's own origin as `BaseAddress`, so API calls use relative URLs (`api/habits`). Because the UI and the API are on the same origin, the browser sends the `jwt` cookie with these requests without extra configuration.

Each feature has a client class (`HabitsClient`) registered as `Scoped`, which wraps the calls to its endpoints. It converts a failed call into an `ApiException` with a message for the user: `400` shows the validation messages, `409` and `500` the `message` from the body, `404` and `401` a fixed text, and a network failure "The server cannot be reached".

### PWA and the service worker

- `service-worker.published.js` caches every file listed in `service-worker-assets.js`, which the build generates with a content hash per file. Navigation requests are answered with the cached `index.html`
- API calls are not cached; they always go to the network
- After a new version is deployed, the browser installs the new service worker in the background. The new version shows the next time the app is opened, after all open windows of the app are closed
- Fonts: MudBlazor's default typography uses Roboto, which is not loaded (the MudBlazor docs load it from Google Fonts). The browser uses the next font in the list (Helvetica, Arial, sans-serif), so no file comes from another host

## OpenAPI

- Served at `/openapi/v1.json` (raw JSON)
- Interactive UI at `/scalar/v1` (development only)
- No Swashbuckle — uses .NET built-in OpenAPI + Scalar
