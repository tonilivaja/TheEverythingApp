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

Protected endpoints need the `jwt` cookie: call `POST /api/auth/login` first from the same browser session. An `Authorization: Bearer` header is not read.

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

### Run all tests (once test projects exist)
```
dotnet test
```

## Dev Credentials (local only)

| What | Value |
|---|---|
| DB host | `localhost:5432` |
| DB name | `theeverythingapp` |
| DB user | `appuser` |
| DB password | `devpassword123` |
| JWT issuer/audience | `TheEverythingApp` |
| JWT expiry | 1440 minutes (24h) |
| API URLs | `https://localhost:7126`, `http://localhost:5193` |
| CORS allowed origin | `http://localhost:5173` (`Cors:AllowedOrigin`), left over from the removed React client |
