# Useful Commands

## Local Development

### Start PostgreSQL
```
docker compose -f docker/docker-compose.yml up -d
```

### Stop PostgreSQL
```
docker compose -f docker/docker-compose.yml down
```

### Run the API
```
dotnet run --project src/TheEverythingApp.WebAPI
```

This uses the first launch profile (`http`, port 5193 only). To get HTTPS on `https://localhost:7126` as well (the `jwt` cookie is `Secure`, and the Scalar URL below uses HTTPS), run:
```
dotnet run --project src/TheEverythingApp.WebAPI --launch-profile https
```

This also serves the Blazor frontend at `https://localhost:7126/`. The Web project is built together with the WebAPI, so after a change to it, stop and run the command again, then reload the page. The development service worker does not cache anything, so a reload shows the new build.

### Debug the frontend

The WebAPI is set up for client debugging (`UseWebAssemblyDebugging()` and `inspectUri` in its launch profiles). Both launch profiles have `launchBrowser: true`, so Visual Studio opens the app in the browser at the profile's first URL. `dotnet run` ignores this setting and opens no browser. In Visual Studio, start the WebAPI project with the `https` profile and set breakpoints in the `.razor` and `.cs` files of `TheEverythingApp.Web`. In the browser, `Shift+Alt+D` on the app page shows how to attach the browser's debugger.

### Publish

```
dotnet publish src/TheEverythingApp.WebAPI -c Release -o <folder>
```

The output contains the Web files in `wwwroot/`, including the caching service worker.

### Open Scalar UI
```
https://localhost:7126/scalar/v1
```

Protected endpoints need the `jwt` cookie: call `POST /api/auth/login` first from the same browser session. An `Authorization: Bearer` header is not meant to be used (it works at the moment, see the known issue in [roadmap.md](./roadmap.md#infrastructure-planned)).

### Check DB via psql (inside container)
```
docker exec -it theeverythingapp-db psql -U appuser -d theeverythingapp
```

## EF Core Migrations

### Add migration
```
dotnet ef migrations add <MigrationName> --project src/TheEverythingApp.Infrastructure --startup-project src/TheEverythingApp.WebAPI
```

### Apply migrations
```
dotnet ef database update --project src/TheEverythingApp.Infrastructure --startup-project src/TheEverythingApp.WebAPI
```

### Remove last migration (if not yet applied)
```
dotnet ef migrations remove --project src/TheEverythingApp.Infrastructure --startup-project src/TheEverythingApp.WebAPI
```

## Build & Test

### Restore
```
dotnet restore
```

Restores from the Artifactory source in `nuget.config`, which is reachable only from the company network. `api.nuget.org` is blocked on that network.

A build can pass while a fresh restore fails, because `obj/` keeps the results of an earlier restore. To check that restore really works, run:
```
dotnet restore --force
```

### Check for newer or vulnerable packages
```
dotnet list package --outdated
dotnet list package --vulnerable --include-transitive
```

### Build
```
dotnet build --configuration Release
```

### Run all tests
```
dotnet test
```
The tests are in `tests/TheEverythingApp.Tests` (NUnit); in Visual Studio they are in the Test Explorer. The tests in `Integration/` need Docker Desktop running: they start their own `postgres:17` container on a random port and delete it at the end. They do not use the app's database or a running API. A run takes about 15 seconds.

- Only the unit tests (no Docker): `dotnet test --filter "FullyQualifiedName!~Integration"`
- One feature: `dotnet test --filter "FullyQualifiedName~Body"`
- Testcontainers also starts `testcontainers/ryuk:0.14.0`, which deletes the containers when a run is killed. The image comes from Docker Hub, which cannot be reached on the company network or VPN. Pull it once on another network (`docker pull testcontainers/ryuk:0.14.0`), or run the tests with `TESTCONTAINERS_RYUK_DISABLED=true` (PowerShell: `$env:TESTCONTAINERS_RYUK_DISABLED = "true"`). Without Ryuk, a run that is killed (for example by stopping the debugger) leaves a container behind; `docker ps -a` shows it with a random name and the image `postgres:17`, and `docker rm -f <name>` deletes it

## Dev Credentials (local only)

| What | Value |
|---|---|
| DB host | `localhost:5432` |
| DB name | `theeverythingapp` |
| DB user | `appuser` |
| DB password | `devpassword123` |
| JWT issuer/audience | `TheEverythingApp` |
| JWT expiry | 86400 minutes (60 days); the cookie also expires after 60 days |
| API URLs | `https://localhost:7126`, `http://localhost:5193` |
