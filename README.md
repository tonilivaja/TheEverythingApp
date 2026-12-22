# TheEverythingApp

A personal assistant app for a single user. It currently tracks habits; more features are planned.

- **Backend**: .NET 10 Web API with PostgreSQL, in `src/`
- **Frontend**: Blazor WebAssembly, in `src/`, served by the API. It has sign-in and registration, but no habits pages yet, so habits are still managed through the API browser.

This file explains how to run and use the app on a local Windows machine. Project internals are documented in [AGENTS.md](AGENTS.md) and the skill it links to.

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [Docker Desktop](https://www.docker.com/products/docker-desktop/), for the database

## First-time setup

Run these once, from the repository root.

1. Install the EF Core command-line tool:
   ```
   dotnet tool install --global dotnet-ef
   ```
2. Trust the local HTTPS development certificate:
   ```
   dotnet dev-certs https --trust
   ```

## Start the app

Two things must run: the database and the API.

### 1. Database

```
docker compose -f docker/docker-compose.yml up -d
```

This starts PostgreSQL 17 on port 5432. The data is kept in a Docker volume, so it survives a restart.

The first time, and after every new migration, create or update the tables:

```
dotnet ef database update --project src/TheEverythingApp.Infrastructure --startup-project src/TheEverythingApp.WebAPI
```

### 2. API

```
dotnet run --project src/TheEverythingApp.WebAPI --launch-profile https
```

The API listens on `https://localhost:7126`. Use the `https` profile; the session cookie is marked `Secure`, and the addresses below use HTTPS.

The same address serves the frontend: open `https://localhost:7126/`. When Visual Studio starts the API, it opens this page in the browser.

## Use the app

### Create an account and sign in

1. Open `https://localhost:7126/`. Without a session, the app shows the sign-in page.
2. The first time, choose **Register** and enter a username (3 to 15 characters) and a password (at least 6 characters) twice. The app signs you in after registering.
3. Later, sign in with the same username and password.
4. The app bar shows your username and a sign-out button. The menu button opens the navigation drawer.

You stay signed in for 24 hours. After that, the app shows the sign-in page again. In the app installed on the iPhone home screen, you sign in once separately, because it does not share cookies with Safari.

### Use the API browser

The frontend has no habits pages yet. For habits, open the API browser at `https://localhost:7126/scalar/v1` in the same browser where you signed in to the app, so the session cookie is sent. If you are not signed in there, call `POST /api/auth/login` first. Every operation below is a request you send from the API browser.

### Habits

- **Create a habit**: `POST /api/habits` with a name (up to 25 characters), an optional description, and a tracking type:
  - `Binary`: you either did it or you did not.
  - `Quantified`: it has a target value and a unit, for example 5 km.
- **List, change or delete habits**: `GET /api/habits` (add `?includeInactive=true` to include inactive ones), `PUT /api/habits/{id}`, `DELETE /api/habits/{id}`. The tracking type cannot be changed after creation, and deleting a habit deletes its entries.
- **Mark a habit as done**: `POST /api/habits/{id}/entries` with the date, optionally notes (up to 500 characters), and for Quantified habits optionally the actual value. Each habit can have one entry per day. To undo, call `DELETE /api/habits/{id}/entries/{entryId}`.
- **See past entries**: `GET /api/habits/{id}/entries`, optionally with `?from=` and `?to=` dates.
- **See statistics**: `GET /api/habits/{id}/stats?today=YYYY-MM-DD`, with your local date. It returns the total number of completions, the current and longest streak, and the completion rate for the last 7 and 30 days.

## Stop the app

- Press `Ctrl+C` in the API terminal.
- Stop the database:
  ```
  docker compose -f docker/docker-compose.yml down
  ```
  The data is kept. To delete the data as well, add `-v` to the command.

## Troubleshooting

| Problem | Cause and fix |
|---|---|
| Endpoints return `401` in the API browser | You are not signed in, or the 24-hour session has expired. Sign in in the app or call `POST /api/auth/login`. |
| Sign-in shows "Login failed (500)." | The API cannot reach the database. Start the database container with the `docker compose` command above. |
| The API fails on startup or on the first request with a database connection error | The database container is not running. Start it with the `docker compose` command above. |
| The API returns an error that a table does not exist | The migrations were not applied. Run the `dotnet ef database update` command above. |
| `dotnet restore` or `dotnet build` fails with `NU1301` (source cannot be reached) | The packages come from the company Artifactory proxy in `nuget.config`, which is reachable only from the company network. |
| `dotnet restore` fails with `NU1100` and "PackageSourceMapping is enabled" | The `packageSourceMapping` `<clear />` was removed from `nuget.config`, so a mapping from the user-level `%APPDATA%\NuGet\NuGet.Config` applies. Put it back. |
| `dotnet ef` is not recognized | The EF Core tool is not installed. See [First-time setup](#first-time-setup). |
| The browser shows a certificate warning for `https://localhost:7126` | The development certificate is not trusted. Run `dotnet dev-certs https --trust`. |
| Port 5432 is already in use | Another PostgreSQL instance is running on this machine. Stop it, or change the port in `docker/docker-compose.yml` and in the connection string in `appsettings.Development.json`. |

## Local settings

These values are for local development only and are stored in `src/TheEverythingApp.WebAPI/appsettings.Development.json` and `docker/docker-compose.yml`.

| Setting | Value |
|---|---|
| API and frontend | `https://localhost:7126` |
| API browser | `https://localhost:7126/scalar/v1` |
| Database | `localhost:5432`, database `theeverythingapp`, user `appuser`, password `devpassword123` |
