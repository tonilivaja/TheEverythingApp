# TheEverythingApp

A personal assistant app for a single user. It currently tracks habits; more features are planned.

- **Backend**: .NET 10 Web API with PostgreSQL, in `src/`
- **Frontend**: Blazor WebAssembly, in `src/`, served by the API. It has sign-in, registration and the Habits pages.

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
4. The sidebar on the left has the pages, and at the bottom your username and a sign-out button. On a phone, the menu button at the top left opens it.

The app is light or dark depending on the setting of your device, and switches when that setting changes.

You stay signed in for 24 hours. After that, the app shows the sign-in page again. In the app installed on the iPhone home screen, you sign in once separately, because it does not share cookies with Safari.

### Habits

The **Dashboard** (the first page after signing in) shows how many habits you have filled in today, how many are on track this week, the average completion of the last 7 days, your best current streak, and a table of this week with every habit's ✓, ✗ or amount per day. **Fill in** opens the month view.

Open **Month view** or **Habits** in the sidebar. All dates are the local date of the device you use, and are written as 22.12.2026., whatever the language of the browser.

**Month view** is a table like a spreadsheet: one row per day, one column per habit, and a summary row after every week.

- A week runs Monday to Sunday and belongs to the month of its Monday. For example, December 2026 starts on Monday 7 December (1 to 6 December are in November), and its last week runs to Sunday 3 January 2027. ‹ and › switch months; **Today** goes back to the current month.
- **Tap a cell** to fill in a day. For a habit done or not done (without labels), each tap changes the cell: empty → ✓ (done) → ✗ (not done) → empty. For an amount or labels a dialog opens; the amount starts empty, and a habit with labels has a Done / Not done choice. Tap a filled cell to change or delete the entry. Days after today cannot be filled in.
- For an amount, enter 0 on a day with nothing to report: the week's average is shown only when all 7 days have a value. Until then the summary says how many days are missing, and past days without a value show "–".
- Mark every day of a done or not done habit with ✓ or ✗. A finished week with days left empty shows how many are missing instead of a color.
- **Summary colors**: green when the goal is met, red when it is not. The current week has no color, except when the result is already certain: for example an "at least 4 days" goal is green after the 4th ✓ and red after the 4th ✗, and an "at most 2 days" limit is red after the 3rd ✓. A habit without a goal has no color. Hover over a summary cell for an explanation.
- The table scrolls sideways on a phone; the day column and the habit names stay in place. The current month opens at today's row.

The **Habits** page is for creating and managing habits and shows streak statistics:

- **Create a habit**: **New habit**. Enter a name (2 to 25 characters), an optional description (up to 50 characters), and a tracking type:
  - **Binary**: you either did it or you did not. It can have a weekly goal: at least or at most a number of days per week, for example at least 4 trainings. Turn on **Record labels** to note what you did each day, for example "Push" or "Legs" for training, or several supplements for one day.
  - **Quantified**: it has a daily goal, at least or at most a target value, with an optional unit (up to 10 characters). For example at least 10000 steps, or at most 2200 kcal.
  The tracking type cannot be changed later. The goals color the weekly summary in the month view.
- **Mark a habit as done today**: check the box next to it. For a Quantified habit, a dialog asks for the amount (filled in with the target) and optional notes. For a habit with labels, the dialog asks for the labels: type a new one and press Enter, or click one you used before. Uncheck the box to remove today's entry. If today is marked ✗ in the month view, checking the box changes it to done. Streaks and percentages count only days marked done.
- **Log an entry for another day, or with notes**: the menu (⋮) next to the habit → **Log entry**. You can choose any date up to today. Each habit can have one entry per day.
- **See statistics**: each habit shows its current and longest streak, the number of completions, and the completion rate for the last 7 and 30 days.
- **See past entries**: click the habit's name. The details page shows the statistics and all entries, newest first, and can be limited with From and To dates. To change an entry, tap its cell in the month view.
- **Change a habit**: the menu → **Edit**, or the pencil on the details page. Turning off **Active** hides the habit from the list and keeps its history; **Show inactive** shows it again.
- **Delete a habit**: the menu → **Delete**. This deletes all its entries as well.

### API browser

The API can also be used directly at `https://localhost:7126/scalar/v1`, for example for scripts. Open it in the same browser where you signed in to the app, so the session cookie is sent, or call `POST /api/auth/login` there first.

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
