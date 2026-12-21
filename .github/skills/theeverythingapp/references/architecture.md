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
│   │   └── backend.yml          # CI: restore + build on push/PR to main
│   └── skills/
│       └── theeverythingapp/    # This skill
├── docker/
│   └── docker-compose.yml       # Local PostgreSQL container
├── src/
│   ├── TheEverythingApp.Contracts/      # Request/response DTOs and the enums they use
│   ├── TheEverythingApp.Application/    # Business logic, entities, interfaces
│   ├── TheEverythingApp.Infrastructure/ # EF Core, services, JWT, BCrypt
│   └── TheEverythingApp.WebAPI/         # Controllers, Program.cs, HTTP layer
└── tests/                       # Empty — to be added
```

There is no frontend project yet. Planned: a Blazor WebAssembly project under `src/` that references `Contracts`, with the WebAPI serving the Blazor files (see [roadmap.md](./roadmap.md#frontend-blazor)).

## Project References

```
WebAPI → Application
WebAPI → Infrastructure
Infrastructure → Application
Application → Contracts
Contracts → (nothing)
```

`Infrastructure` and `WebAPI` use `Contracts` through their reference to `Application` (project references are transitive in SDK-style projects).

`Contracts` and `Application` have zero external NuGet dependencies. They only reference the .NET base class library. `Contracts` must stay that way, because the planned Blazor WebAssembly project will reference it and everything in it runs in the browser.

## Layer Responsibilities

| Layer | Responsibility |
|---|---|
| `Contracts` | Request and response records sent over HTTP, with their validation annotations, and the enums they use (`TrackingType`) |
| `Application` | Entities, internal records such as `LoginResult`, service interfaces, config models |
| `Infrastructure` | Service implementations, EF Core DbContext, migrations, EF configs, JWT, BCrypt |
| `WebAPI` | Controllers, Program.cs, middleware config, HTTP concern only |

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

## Database

- **Engine**: PostgreSQL 17
- **Local**: Docker container `theeverythingapp-db`, port 5432, DB `theeverythingapp`, user `appuser`
- **ORM**: EF Core with `ApplyConfigurationsFromAssembly` — all entity configs live in `Infrastructure/Persistence/Configurations/`
- **Migrations**: Located in `Infrastructure/Migrations/`

## Authentication

- JWT, delivered in an httpOnly cookie named `jwt` — never in a response body and never in an `Authorization` header
- The JwtBearer handler is still used for validation; `OnMessageReceived` in `Program.cs` sets the token from `Request.Cookies["jwt"]`. A token sent as `Authorization: Bearer ...` is ignored
- Cookie options (set in `AuthController.SetJwtCookie`): `HttpOnly`, `Secure`, `SameSite=Strict`, expires after 1 day. The cookie lifetime is hard-coded and separate from `Jwt:ExpiryMinutes`; both are 24h today
- HMAC-SHA256 signing
- Token claims: `sub` (user ID), `unique_name` (username), `jti`
- Configured via `Jwt` section in appsettings
- All feature endpoints use `[Authorize]` attribute
- Public auth endpoints: `/api/auth/register`, `/api/auth/login`. `/api/auth/me` and `/api/auth/logout` carry `[Authorize]` on the action
- Controllers read the current user ID from `User.FindFirstValue(ClaimTypes.NameIdentifier)` (the `sub` claim, mapped on the way in)

### Token flow

`AuthService.LoginAsync` only verifies credentials and returns a `LoginResult(UserId, Username)`. The controller then calls `IJwtService.GenerateToken(loginResult)` and writes the cookie. `AuthService` does not depend on `IJwtService`, and `IJwtService` only creates tokens — validation is done by the JwtBearer handler.

## CORS

- Policy `Frontend` in `Program.cs`: single origin from `Cors:AllowedOrigin` (falls back to `http://localhost:5173`), any header, any method, `AllowCredentials()` so the cookie is sent
- `UseCors("Frontend")` runs before `UseAuthentication`
- The origin `http://localhost:5173` (in the fallback and in `appsettings.Development.json`) is the Vite dev server of the removed React client. Nothing uses it now. The planned Blazor frontend is served by the API from the same origin, so the CORS policy will not be needed; removing it needs the owner's approval

## Frontend

None at the moment. The React client was removed and will be replaced by Blazor WebAssembly served by the API from one Azure Container App; see [roadmap.md](./roadmap.md#frontend-blazor) for the design. Until then the API is used through the Scalar UI.

## OpenAPI

- Served at `/openapi/v1.json` (raw JSON)
- Interactive UI at `/scalar/v1` (development only)
- No Swashbuckle — uses .NET built-in OpenAPI + Scalar
