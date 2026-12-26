# TheEverythingApp

A personal assistant app for a single user. It currently tracks habits; more features are planned.

- **Backend**: .NET 10 Web API with PostgreSQL, in `src/`
- **Frontend**: Blazor WebAssembly, in `src/`, served by the API. It has sign-in, registration, the dashboard, the Habits pages, the Workouts pages, the Body log pages, the To-do pages, the Birthdays page and Settings (password, export and import).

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

You stay signed in for 60 days. After that, the app shows the sign-in page again. In the app installed on the iPhone home screen, you sign in once separately, because it does not share cookies with Safari.

### Habits

The **Dashboard** (the first page after signing in) shows how many habits you have filled in today, how many are on track this week, the share of days in the last 7 days that met the goal (average of all habits), your best week streak, and a table of this week with every habit's ✓, ✗ or amount per day. Tap a day up to today to fill it in, the same as in the month view. **Month view** opens the month. Below the table, the dashboard shows four numbers about your open to-dos: overdue, due today, due in the next 7 days, and high priority. Tap one to open the To-do page. Below the numbers it lists your to-dos that are overdue or due in the next 3 days (see [To-do](#to-do)).

Open **Month view**, **Year view** or **Habits** in the sidebar. All dates are the local date of the device you use, and are written as 22.12.2026., whatever the language of the browser.

**Month view** is a table like a spreadsheet: one row per day, one column per habit, and a summary row after every week.

- A month shows its own days, 1 to 31 (or 28, 29, 30). A week runs Monday to Sunday, so the first and last week of a month can be only a few days long. ‹ and › switch months; **Today** goes back to the current month.
- **Weeks split between two months**: the summary is always for the whole week, Monday to Sunday, and is shown in both months. For example, the week of 28 December 2026 to 3 January 2027 has a summary row at the end of December and at the start of January, both with the result of all 7 days. The row says "Whole week 28.12. – 03.01.". The goal is not reduced for the shorter part.
- **Tap a cell** to fill in a day. For a habit done or not done (without labels), each tap changes the cell: empty → ✓ (done) → ✗ (not done) → empty. For an amount or labels a dialog opens; the amount starts empty, and a habit with labels has a Done / Not done choice. Tap a filled cell to change or delete the entry. Days after today cannot be filled in.
- **Notes on a ✓ or ✗ day**: press and hold the cell for half a second (on a computer, right-click it). The entry dialog opens, with Done / Not done and Notes. This works on the dashboard too.
- For an amount, enter 0 on a day with nothing to report: the week's average is shown only when all 7 days have a value. Until then the summary says how many days are missing, and past days without a value show "–".
- Mark every day of a done or not done habit with ✓ or ✗. A finished week with days left empty shows how many are missing instead of a color.
- **Day colors**: each filled-in day is green when it meets the goal and red when it does not, on the dashboard as well. An amount is compared with the daily target, for example 2,500 kcal is red for "at most 2,200 kcal". For an "at most" habit, a ✓ is red and a ✗ is green. An amount without a target has no color.
- **Summary colors**: green when the goal is met, red when it is not. The current week has no color, except when the result is already certain: for example an "at least 4 days" goal is green after the 4th ✓ and red after the 4th ✗, and an "at most 2 days" limit is red after the 3rd ✓. A habit without a goal has no color. Hover over a summary cell for an explanation.
- A small blue dot after a value means the entry has notes. Hover over the cell to read them, or open the habit's details page.
- The table scrolls sideways on a phone; the day column and the habit names stay in place. The current month opens at today's row.

**Year view** (sidebar, or the button in the month view) shows one row per month and one column per habit, with a total row for the year. ‹ and › switch years. Tap a month to open it.

- A habit with a weekly goal shows how many weeks were on track, for example 3/4, and the days done below. A week counts in the month where its Thursday is, so every week counts once. A finished month is green when every week was on track and red when a week missed the goal.
- An amount shows the average per day for the month, green or red when every day of the month has a value.
- A done or not done habit without a goal shows the days done, for example 17/31.
- The current month has no color. Months before a habit was created are empty.

The **Habits** page is for creating and managing habits and shows streak statistics:

- **Create a habit**: **New habit**. Enter a name (2 to 25 characters), an optional description (up to 50 characters), and a tracking type:
  - **Binary**: you either did it or you did not. It can have a weekly goal: at least or at most a number of days per week, for example at least 4 trainings. Turn on **Record labels** to note what you did each day, for example several supplements for one day. Turn on **Filled in from workouts** for a training habit (see [Training](#training)).
  - **Quantified**: it has a daily goal, at least or at most a target value, with an optional unit (up to 10 characters). For example at least 10000 steps, or at most 2200 kcal.
  The tracking type cannot be changed later. The goals color the weekly summary in the month view.
- **Mark a habit as done today**: check the box next to it. For a Quantified habit, a dialog asks for the amount (filled in with the target) and optional notes. For a habit with labels, the dialog asks for the labels: type a new one and press Enter, or click one you used before. Uncheck the box to remove today's entry. If today is marked ✗ in the month view, checking the box changes it to done.
- **Log an entry for another day, or with notes**: the menu (⋮) next to the habit → **Log entry**. You can choose any date up to today. Each habit can have one entry per day.
- **See statistics**: each habit shows:
  - **Week streak**: weeks in a row on track, with the best one below. A week is on track by the same rules as the green summary in the month view. The current week counts once its goal is reached; until then the streak shows the finished weeks. A habit without a goal shows "–".
  - **7 days** and **30 days**: the share of days that met the goal. For an amount, a day within the target; for an "at most" habit, a day marked ✗; for other done or not done habits, a day marked ✓. Days before the habit was created are not counted, and today counts once it is filled in.
  The details page also shows how many of the last finished weeks (at most 12) were on track.
- **Change the order**: **Reorder**, then the arrows next to each habit, then **Done**. The order is also used in the month view and on the dashboard.
- **See past entries**: click the habit's name. The details page shows the statistics, the charts and all entries, newest first, and can be limited with From and To dates. The pencil next to an entry changes it, including its notes.
- **Charts** on the details page, for the last 4 weeks, 3 months or 12 months:
  - An amount (steps, calories) is a line of the daily values with the target as a dashed line; each day is a green or red point. For 12 months, each point is a week's average.
  - A done or not done habit shows bars of the days done per week, green or red by the week's result, with the weekly goal as a dashed line.
  - A strip under the chart shows each week's result. Hover over a point, bar or week for its numbers.
- **Change a habit**: the menu → **Edit**, or the pencil on the details page. Turning off **Active** hides the habit from the list and keeps its history; **Show inactive** shows it again.
- **Delete a habit**: the menu → **Delete**. This deletes all its entries as well.

### Training

Open **Workouts** or **Workout types** in the sidebar, under Training.

- **Workout types** are the workouts you do, for example "Gym push power". Each has a name (2 to 40 characters), a kind (Strength, Cardio or Mobility) and the muscle groups it trains (Chest, Shoulders, Biceps, Triceps, Forearms, Upper back, Lower back, Core, Glutes, Quadriceps, Hamstrings, Calves; optional). Create them with **New type**, on the Workout types page or in the Log workout dialog.
- **Log a workout**: **Log workout**. Choose the date (up to today) and the type; the duration in minutes and notes (up to 500 characters) are optional. You can log several workouts on one day. Change or delete a workout with the menu (⋮) in the log.
- **Statistics**: the Workouts page shows, for the chosen period (this year when the page opens; you can choose this week, last week, this month, …, or custom dates) and optionally one type: the number of workouts, days with a workout, the average per week, the total time, and the workouts by kind, by type and by muscle group. A workout counts for every muscle group of its type; if you change a type's muscle groups, the statistics of its past workouts change too.
- **A type you no longer do**: edit it and turn off **Active**. It is then not offered for new workouts, and its workouts stay in the log and the statistics. A type with workouts cannot be deleted.
- **Training in the habit lists**: create a Binary habit with **Filled in from workouts** turned on (only when creating, and only one habit). It is always first in the habit lists and on the dashboard, and cannot be moved. A day with a workout is done and shows the workout names in the month view; a past day without a workout counts as not done (a rest day). Today stays open until you log a workout. You cannot fill in its days by hand: checking its box, or tapping one of its cells, opens Log workout for that day. The weekly goal works as for other habits, for example at least 4 days per week.

### Body log

Open **Body log** or **Measures** in the sidebar, under Body. The body log is for measurements you take now and then, for example every week or every few weeks; there is no schedule and no streak.

- **Measures** are what you measure. Create them on the Measures page with **New measure**: a name (2 to 30 characters, for example Weight, Waist or Left biceps), a unit (kg, cm, %), and optionally a goal: **Lower is better** or **Higher is better**, with a target value. The goal decides the colors: for "lower is better" a decrease is green and an increase red. A measure without a goal has no colors.
- **Log measurements**: on the Body log page. Choose the date (up to today) and fill in the measures you measured; leave the others empty. Each field shows your last value. The notes are saved with every value you enter. Logging a measure again on the same date replaces its value.
- **The Body log page** has a card per measure: the latest value, how long ago you measured it (amber after 30 days), the change since the measurement before, a small chart and the change over the chosen period (3 months, 12 months or all). With a target, the card says how far you still have to go, with a bar from your first measurement to the target.
- **A measure's page** (tap its card): the lowest, highest and average value and the change in the period, the change since the first measurement, a chart (the dashed line is the target; each point is green or red by the change from the one before), and all measurements with the change from the one before. The pencil changes or deletes a measurement.
- **A measure you no longer take**: edit it and turn off **Active**. It disappears from the Body log page and its measurements are kept. Deleting a measure deletes its measurements; the app asks first.

### To-do

Open **To-do** in the sidebar.

- **Add a to-do**: type it in the field at the top and press Enter (or **Add**). Choose the priority (High, Medium, Low) and the deadline first; they stay set for the next one, so you can add several in a row. **New to-do** opens a dialog that also has notes (up to 1000 characters). A title can be up to 200 characters.
- **Deadline**: you choose a period, and the app sets the date: in 1, 2 or 3 days, end of this week, end of next week, end of this month, end of this quarter, or end of this year, or no deadline. The list shows the date next to each choice. Weeks end on Sunday; quarters end on 31.3., 30.6., 30.9. and 31.12. There is no way to pick another date.
- **The list** groups open to-dos by deadline: Overdue (red), Today, Next 7 days, Later, No deadline. In each group, high priority comes first. Notes show below the title.
- **Complete a to-do**: check its box. It moves to **Completed** at the bottom. Uncheck it to reopen it.
- **Change a to-do**: tap its title, or the menu (⋮) → **Edit**. To change the deadline, choose a new period; **Keep** leaves the date as it is.
- **Archive**: the menu → **Archive**, or **Archive all completed** above the completed list. Archived to-dos are on the **Archived** page (sidebar or the button at the top), where you can **Restore** them or **Delete now**. An archived to-do is deleted automatically 7 days after it was archived; the Archived page shows the date.
- **Delete**: the menu → **Delete**. This cannot be undone.
- **Reminders**: the dashboard lists open to-dos that are overdue or due in the next 3 days. Check one there to complete it. The app sends no notifications.

### Birthdays

Open **Birthdays** in the sidebar, under People.

- **Add a birthday**: **New birthday**. Enter the name (2 to 50 characters), the day and the month, and optionally the year and notes (up to 500 characters, for example gift ideas). Below the date, the dialog shows when the next birthday is and how old the person turns. A date that does not exist, such as 31 April, cannot be saved; 29 February can be saved without a year or with a leap year. The year cannot be in the future.
- **The list** is sorted by the next birthday, today first. It shows the date, how many days until the next birthday, the age the person turns and the current age (only with a year). The birthdays the dashboard shows are highlighted.
- **29 February**: in years that are not leap years, the birthday is shown on 28 February.
- **Change or delete**: the menu (⋮) → **Edit** or **Delete**. Delete asks first.
- **Reminders**: the dashboard shows a notice at the top for birthdays today and in the next 3 days. The app sends no notifications.

### Settings

Open **Settings** in the sidebar.

- **Change your password**: enter the current password and the new one (at least 6 characters) twice. Devices that are already signed in stay signed in until their session ends.
- **Export**: choose a period (all dates, this week, last week, this month, last month, this year, last year, or custom dates) and **Download**. The file is a JSON file with all your habits and their entries and your workouts and body measurements in that period, and all your workout types, body measures, birthdays and to-dos, including archived to-dos (the period does not apply to them). Keep it as a backup.
- **Import**: **Choose file** and pick a file exported from this app. The page shows what is in it. Choose which period of the file to import, and whether an entry in the file replaces an entry you already have on the same date (otherwise your entry is kept). Then **Import**.
  - Habits are matched by name. A habit you do not have is created as it is in the file. A habit you have keeps its settings; only its entries are imported.
  - A habit in the file with the same name as one of yours but another tracking type (for example Binary and Quantified) is not imported. The page names it.
  - To-dos are all imported, whatever the period. A to-do with the same title and creation time as one you have is the same to-do: it is replaced when you chose to replace, otherwise kept. A to-do in the file that was archived more than 7 days ago is deleted after the import.
  - Workout types are matched by name; a type you do not have is created. Workouts in the period are imported; a workout with the same type, date and creation time as one you have is the same workout (replaced or kept, as for to-dos). The habit filled in from workouts is not imported when you already have one.
  - Body measures are matched by name; a measure you do not have is created. Measurements in the period are imported; a measurement of the same measure on the same date as one you have is replaced or kept, as for entries.
  - Birthdays are all imported, whatever the period. A birthday with the same name, day and month as one you have is the same birthday: replaced when you chose to replace, otherwise kept. A birthday on a date that does not exist (29 February of a year that is not a leap year) is skipped.
  - The import is complete or nothing is imported. A file can be up to 20 MB.

### API browser

The API can also be used directly at `https://localhost:7126/scalar/v1`, for example for scripts. Open it in the same browser where you signed in to the app, so the session cookie is sent, or call `POST /api/auth/login` there first.

## Run the tests

```
dotnet test
```

The tests are in `tests/TheEverythingApp.Tests`; in Visual Studio, use the Test Explorer. Docker Desktop must be running: the database and API tests start their own PostgreSQL container and delete it at the end. They do not touch your data and do not need the API to be running.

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
| Endpoints return `401` in the API browser | You are not signed in, or the 60-day session has expired. Sign in in the app or call `POST /api/auth/login`. |
| Sign-in shows "Login failed (500)." | The API cannot reach the database. Start the database container with the `docker compose` command above. |
| The app shows "Something went wrong on the server." | The API had an unexpected error; the API terminal (or the Visual Studio output) shows the exception. The most common cause is that the database container is not running: start it with the `docker compose` command above. |
| `dotnet test` fails with "failed to resolve reference docker.io/testcontainers/ryuk" | Docker Hub cannot be reached (company network or VPN). Pull the image once on another network with `docker pull testcontainers/ryuk:0.14.0`, or set `TESTCONTAINERS_RYUK_DISABLED=true` for the test run. See `commands.md` in the skill. |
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
