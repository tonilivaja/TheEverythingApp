# Coding Conventions

## General

- **Target framework**: .NET 10
- **Nullable reference types**: enabled (use `?` explicitly for nullable, `string.Empty` over `null` for required strings)
- **Entity IDs**: `public int Id { get; private set; }` — DB sets it, application code never sets it
- **Async**: all service and repository methods are async, suffixed with `Async`
- **No comments** on obvious code; section dividers `// ── SECTION ───` used in longer files
- **Code style**: set in `.editorconfig` in the repository root: tab indentation (tab width 4), file-scoped namespaces, braces on their own line, `var`, no `this.`, `string` over `String`, private fields named `_camelCase`. All rules are at `suggestion` level, so they show in the IDE and do not affect `dotnet build`. Files under `Migrations/` are marked as generated code

## Entities

- Live in `Application/Features/{Feature}/`
- Navigation properties always paired with explicit FK: `public int HabitId { get; set; }` + `public Habit Habit { get; set; } = null!;`
- Collection navigation properties initialized with `= []`
- `CreatedAt` defaults to `DateTime.UtcNow`

## DTOs

- C# `record` types — one file per feature named `{Feature}Dtos.cs`, in `Contracts/Features/{Feature}/` (namespace `TheEverythingApp.Contracts.Features.{Feature}`)
- Only types sent over HTTP go into `Contracts`, together with the enums they use. Records passed only between layers (such as `LoginResult`) stay in `Application/Features/{Feature}/`. The exception is a rule that the API and the client must apply the same way: it goes into `Contracts` as plain code without dependencies, so both use one implementation. `HabitWeek` (the weekly goal rules: the API's week streaks and the month view's summary rows) is the only one
- `Contracts` has no NuGet packages and no reference to another project
- Separate records for each direction and operation: `CreateXRequest`, `UpdateXRequest`, `XResponse`, `XStatsResponse`, etc.
- Data annotations on request records for validation (`[Required]`, `[MinLength]`, `[MaxLength]`)
- `[ApiController]` handles model validation automatically — no manual `ModelState.IsValid` checks

## Services

- Interface in `Application/Features/{Feature}/I{Feature}Service.cs`
- Implementation in `Infrastructure/Features/{Feature}/{Feature}Service.cs`
- Registered in `Infrastructure/ServiceCollectionExtension.cs` as `Scoped`
- Return `null` for not-found cases; throw `RuleViolationException` (`Application/Common/`) for business rule violations. Its message is shown to the user
- Use `.AsNoTracking()` on all read-only queries

## Controllers

- In `WebAPI/Features/{Feature}/{Feature}Controller.cs`
- `[ApiController]`, `[Authorize]`, `[Route("api/[controller]")]` on class
- Auth controller is the only exception — no `[Authorize]` at class level
- Return `NotFound()` when service returns `null`; `Conflict(new { message })` (or `BadRequest`) for `RuleViolationException`. Do not catch other exception types
- Use `CreatedAtAction` for POST responses

## EF Core

- All entity configuration via `IEntityTypeConfiguration<T>` classes in `Infrastructure/Persistence/Configurations/`
- Loaded via `ApplyConfigurationsFromAssembly` in `AppDbContext.OnModelCreating`
- `TrackingType` enum stored as string in DB (`.HasConversion<string>()`)
- DB-level constraints added via `HasCheckConstraint` for rules EF doesn't enforce natively
- Decimal columns use `.HasPrecision(10, 2)`

## Error Handling

- Not-found: return `null` from service → `NotFound()` in controller
- Business rule violation: throw `RuleViolationException` from service → caught in controller → `Conflict(new { message })`. Not `InvalidOperationException`: EF Core throws that one too, for example when the database cannot be reached, and a controller catching it would return a database error as `409`
- Any other exception: `UseExceptionHandler` in `Program.cs` logs it and returns `500` with `{ message }` (`Program.ServerErrorMessage`), without details. Controllers do not catch other exceptions themselves

## Tests

- NUnit, in `tests/TheEverythingApp.Tests/`. Unit tests in one folder per feature like `src/` (`Habits/`, `Body/`, ...), one test class per class under test (`MonthGridTests`)
- Database and API tests in `Integration/`. `TestDatabase` (a `[SetUpFixture]` for that namespace) starts one `postgres:17` container with Testcontainers per test run and applies the migrations; only these tests need Docker
  - Service tests derive from `DatabaseTest`: every test starts with empty tables (`TRUNCATE ... RESTART IDENTITY`), `Db` is the context for the service under test, `NewContext()` a second one for checking what was saved
  - API tests use `ApiFactory` (`WebApplicationFactory<Program>` with the test database's connection string, over `https://localhost` because the cookie is `Secure`). `EnsureDatabase()` fails before any request when the API would use another database
  - Never point a test at the app's database or at a running API
- Test names describe the rule in words (`A_week_ends_on_sunday`); `[TestCase]` for the same rule with several inputs
- Only `Assert.That` with constraints (`Is.EqualTo`, `Has.Member`)
- Dates are fixed, never `DateTime.Today`: `TestDates.Today` is Wednesday 23.12.2026, and `TestDates.D("2026-12-21")` makes a date from a string, because attribute arguments cannot be `DateOnly`
- Tests of number formats set the culture with `[SetCulture("en-US")]`
- A new rule in `Contracts` or in a `Web` helper class (`MonthGrid`, `Deadline`, `BodyText`, ...) gets tests in the same change, and so does a new rule in a service (a `RuleViolationException`, an upsert, a cascade)
- NUnit 5: `Assert.ThrowsAsync` returns a task and must be awaited

## NuGet Packages

- Versions go in `Directory.Packages.props` as `<PackageVersion Include="..." Version="..." />`, sorted by name
- Project files reference a package with `<PackageReference Include="..." />` and no `Version` attribute; a `Version` there is a build error
- Do not add package sources to `nuget.config`. If a package cannot be restored from the Artifactory proxy, report it
- Keep both `<clear />` elements in `nuget.config` (in `packageSources` and `packageSourceMapping`); see [architecture.md](./architecture.md#key-packages) for why

## Dependency Injection

- All infrastructure registrations in `ServiceCollectionExtension.AddInfrastructure()`
- Called once in `Program.cs` — controllers should never `new` up services

## Auth

- Services return data, not tokens: `AuthService` verifies credentials and returns `LoginResult`; the controller generates the JWT and sets the cookie
- Cookie handling lives in the controller only (`SetJwtCookie`, `Response.Cookies.Delete("jwt")`)
- Never put the token in a response body
- Get the current user ID from `User.FindFirstValue(ClaimTypes.NameIdentifier)`

## Frontend

The frontend is `src/TheEverythingApp.Web` (see [architecture.md](./architecture.md#frontend)). 

- Request and response types come from `Contracts`. Do not declare a DTO in `Web`; if the client needs a new field, change the record in `Contracts`
- `Web` references only `Contracts`. Everything in `Web` is downloaded to the browser, so it must not contain secrets or server-side code
- Call the API through the feature's client class (`Features/{Feature}/{Feature}Client.cs`, registered as `Scoped` in `Program.cs`), not from the page. The client uses the injected `HttpClient` with relative URLs (`api/habits`) and throws `ApiException` for a failed call. Do not set an absolute API address and do not add an `Authorization` header; the browser sends the `jwt` cookie
- Pages and dialogs catch `ApiException` and show its message: in the dialog that caused it, otherwise with `ISnackbar`
- Dialogs are `MudDialog` components with a `[CascadingParameter] IMudDialogInstance`. A dialog that saves something calls the API itself, shows errors inside the dialog, and closes with `DialogResult.Ok(savedRecord)`. Open dialogs with `DialogDefaults.Options`
- For grey secondary text use `Class="mud-text-secondary"`. `Color.Primary` is near-black (white in dark mode) and is for the main button of a page; `Color.Success` and `Color.Error` (green and red) are kept for done and goal states. For a result use the status label classes in `app.css` (`status status-green`, `status-red`, `status-neutral`), for a grey label `badge`
- The theme is in `Layout/AppTheme.cs` (light and dark palette, font, border radius, typography). Do not set colors in components or CSS as fixed values; use the `Color` parameters or the MudBlazor CSS variables (`var(--mud-palette-primary)`, `var(--mud-palette-lines-default)`, ...), so dark mode works. The only fixed colors are in `app.css` for the loading screen before Blazor starts, and the `theme-color` in `index.html` and `manifest.webmanifest`; change them together with `AppTheme.cs`
- Cards are `MudPaper Outlined="true"` (a 1 px line and a faint shadow); the top bar, the sidebar and filled buttons are flat. Tables that are not `MudTable` use the `data-table` classes in `app.css`
- Every page starts with `<PageHeader Title="..." Subtitle="..." BackHref="...">` with the page's buttons in `<Actions>`. Do not build a title row by hand
- Form fields use `Variant="Variant.Outlined" Margin="Margin.Dense"` (`MudTextField`, `MudNumericField`, `MudSelect`, `MudDatePicker`). MudBlazor has no global setting for this, so set it on every field
- Format dates with `HabitText.Date` (`Tue 22.12.2026.`) or the current culture, which `Program.cs` sets to English texts with `dd.MM.yyyy.` dates and Monday as the first day of the week. Do not use the browser's culture. Query strings use `LocalDate.ToQuery` (`yyyy-MM-dd`)
- Use MudBlazor components (`MudButton`, `MudTextField`, `MudText`, ...) instead of plain HTML elements with custom CSS. There is no Bootstrap
- `.razor`, `.html`, `.css` and `.js` files use tab indentation like the C# files
- In a `@for` loop, copy the loop variable into a local (`var m = month;`) before using it in child content (the text inside a `MudSelectItem`, `MudMenuItem`, ...) or in an event handler, or use `@foreach`. Child content and handlers run after the loop has finished, so they see the last value of a `for` variable. The month select in `BirthdayDialog` showed 12 empty rows for this reason
- Feature code goes in `Features/{Feature}/` (namespace `TheEverythingApp.Web.Features.{Feature}`), the same slice layout as the backend: the pages and the services they use. `Pages/` has the pages that belong to no feature (Home, NotFound), `Layout/` has the layout. Add `@using TheEverythingApp.Web.Features.{Feature}` to `_Imports.razor` when other components use the feature's types
- Every page requires a signed-in user through `@attribute [Authorize]` in `_Imports.razor`. A page that must work without a session needs `@attribute [AllowAnonymous]`
- Do not handle `401` on each page. `SessionExpiredHandler` signs the user out and the router redirects to the login page
- Login, register and logout go through `CookieAuthenticationStateProvider`, so the auth state is updated. Do not call the `api/auth/` endpoints from a page directly
- Forms use `EditForm` with `DataAnnotationsValidator` and a form model class declared in the page (`private class ...Form`), then build the `Contracts` record from it on submit. The `Contracts` records cannot be the form model: they are immutable, and `DataAnnotationsValidator` does not read attributes on record constructor parameters. When the record has validation attributes, repeat them on the form model and say so in a comment

One rule applies to any client of the API: dates sent to the API (entry dates, the `today` parameter of the stats endpoint) are the user's local calendar date as `YYYY-MM-DD`, not the UTC date. In the Web project, use `LocalDate.Today` (`DateOnly.FromDateTime(DateTime.Now)`) and `LocalDate.ToQuery` for the query string; `DateTime.UtcNow` gives the wrong date.
