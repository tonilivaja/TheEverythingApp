# AGENTS.md

Guidance for AI coding agents working in this repository.

TheEverythingApp is a single-user personal assistant hobby app (habits, bills, goals, body log, and more): a .NET 10 Web API backed by PostgreSQL, targeting Azure. The frontend is Blazor WebAssembly, served by the API; it has the app shell, login and register, the dashboard, the Habits pages, the Workouts pages, the Body log pages, the To-do pages and Settings. It replaced a React + TypeScript client that was removed on 2026-12-01.

## Project context lives in a skill

The detailed project knowledge is not in this file. It is kept in a skill at [`.github/skills/theeverythingapp/`](.github/skills/theeverythingapp/), and this file is the entry point to it.

```
.github/skills/theeverythingapp/
├── SKILL.md                  # Entry point: what the app is, the stack, links to the references
└── references/
    ├── architecture.md       # Solution layout, layers, packages, DB, cookie auth, how the API serves the frontend
    ├── features.md           # What is implemented: entities, endpoints, DTOs
    ├── conventions.md        # Coding rules for the backend (entities, DTOs, services, controllers, EF Core) and the frontend
    ├── commands.md           # Local dev for the API and the database, EF migrations, build commands, dev credentials
    └── roadmap.md            # Planned features, the Blazor frontend design, and decisions made
```

### How it works

- `SKILL.md` starts with YAML frontmatter (`name`, `description`). The `description` says when the skill applies: discussing architecture, adding features, writing code, reviewing decisions, or answering questions about this project. Tools that support skills load it automatically when a task matches; otherwise, read it yourself before starting work.
- `SKILL.md` is deliberately short. It gives the overview and links out to the files in `references/`, which are read on demand, so only load the ones relevant to the task.

### Which reference to read

| If you are... | Read |
|---|---|
| Finding where code belongs, or how the layers depend on each other | [architecture.md](.github/skills/theeverythingapp/references/architecture.md) |
| Changing or extending an existing feature | [features.md](.github/skills/theeverythingapp/references/features.md) |
| Writing any backend or frontend code | [conventions.md](.github/skills/theeverythingapp/references/conventions.md) |
| Running the API, the database, or EF migrations | [commands.md](.github/skills/theeverythingapp/references/commands.md) |
| Starting a new feature, working on the frontend, or questioning an earlier decision | [roadmap.md](.github/skills/theeverythingapp/references/roadmap.md) |

### Keeping it current

The skill is the source of truth for project context, so update it in the same change as the code: a new endpoint or entity goes into `features.md`, a new rule into `conventions.md`, a completed roadmap item gets moved from `roadmap.md` to `features.md`.

When the skill and the code disagree, trust the code and fix the skill.

[`README.md`](README.md) is the owner's guide to running and using the app. It describes behavior that a user sees: field limits, what the pages can do, what is not available in the app yet, and troubleshooting. Update it in the same change when any of these change.

## Things to know before you start

These are covered in full by the skill; they are repeated here because getting them wrong breaks things quickly.

- **Projects**: the code is in `src/`: four backend projects (`Contracts`, `Application`, `Infrastructure`, `WebAPI`) and the frontend `Web`. `tests/TheEverythingApp.Tests` has the NUnit tests.
- **Frontend**: `Web` is Blazor WebAssembly (PWA) with MudBlazor. The WebAPI serves it from the same origin, and it references only `Contracts`, for the DTOs. The app shell, the auth pages, the dashboard, the Habits pages, the Workouts pages, the Body log pages, the To-do pages and Settings exist; open items are in [roadmap.md](.github/skills/theeverythingapp/references/roadmap.md#status).
- **Auth is cookie-based**: login sets an httpOnly `jwt` cookie and the API reads the token only from that cookie. The token is never in a response body. An `Authorization: Bearer` header is meant to be ignored, but is accepted at the moment when there is no cookie (known issue, see [roadmap.md](.github/skills/theeverythingapp/references/roadmap.md#infrastructure-planned)).
- **Local dev**: start the API with `--launch-profile https` (`https://localhost:7126`). The frontend is at `https://localhost:7126/`. The Scalar UI at `https://localhost:7126/scalar/v1` calls the API directly.
- **Prerequisites and first-time setup** (.NET 10 SDK, Docker Desktop, the `dotnet-ef` tool, the trusted HTTPS dev certificate) are in [`README.md`](README.md).

## Rules

### Scope

This is a single-user hobby app. Keep changes small and direct.

- Do what was asked and nothing more. Prefer the simplest solution that works.
- Do not add abstractions, layers, libraries, or configuration options that were not requested.
- If you notice an unrelated problem, report it. Do not fix it as part of another task.

### Writing style

This applies to everything you write: messages to the owner, documentation, code comments, and the skill files.

Write plain, technical English. Keep it as simple as the subject allows, but do not leave out detail or precision to make it shorter.

- State facts directly. Say what something is, what changed, or what is wrong.
- Use the exact technical term, and use the same term every time.
- Do not use contrast for effect. Write "this bug blocks login", not "it's not just a bug; it's a complete deal-breaker".
- Do not use clever or compressed phrases, such as "load-bearing, not bookkeeping". If a sentence needs a second reading, rewrite it.
- Do not use metaphors, slogans, or dramatic wording where a literal description works.
- Do not use marketing or filler words: "robust", "seamless", "powerful", "leverage", "crucially", "simply".
- Do not open with praise or close with a summary of what you just said.
- Use a longer sentence when the explanation needs one. Do not make sentences complex to sound more expert.

### Git

Agents do not commit. Leave all changes in the working tree for the owner to review.

- Never run `git commit`, `git push`, `git merge`, `git rebase`, `git reset`, `git stash`, or anything else that changes history, branches, or the index.
- Never discard working-tree changes: no `git restore`, `git checkout -- <file>`, or `git clean`. The working tree can contain the owner's uncommitted work. To undo your own edit, edit the file back.
- Read-only git commands (`status`, `diff`, `log`, `show`) are fine.

### Ask first

Stop and ask before doing any of these:

- Adding, removing, or upgrading a NuGet package. Versions are set only in `Directory.Packages.props`
- Changing `nuget.config`
- Creating or removing an EF Core migration
- Changing the local database: applying migrations (`dotnet ef database update`), deleting the data volume (`docker compose ... down -v`), or changing tables or data by hand
- Changing the auth or cookie setup (`Program.cs` authentication, adding CORS, `AuthController`, `JwtService`)
- Changing shared configuration: `Directory.Build.props`, `.editorconfig`, `docker/docker-compose.yml`, or any `appsettings*.json` file
- Adding a project to the solution
- Changing anything in `.github/workflows/`

### Never

- Edit an existing migration or `AppDbContextModelSnapshot.cs` by hand
- Put a real secret in any `appsettings*.json` file or anywhere else in the repo. The values in `appsettings.Development.json` are local-only dev values

### Line endings and encoding

All text files use CRLF. This project is developed on Windows only. [`.editorconfig`](.editorconfig) sets `end_of_line = crlf` for editors that read it, but shell tools and scripts ignore it, and the repository has no `.gitattributes`.

- Create new files with CRLF.
- Keep CRLF when editing. Shell tools such as `sed -i`, and scripts that write a bare `\n` line ending, convert a file to LF without warning; check the file after using them.
- Create new files as UTF-8 without a BOM.
- Keep a file's existing encoding when editing, including a UTF-8 BOM where there is one. Some files have one, for example `AppDbContext.cs` and the `.csproj` files.

### Keep the API documentation in sync

When an endpoint or DTO changes, update `features.md`. The DTOs are in the `Contracts` project, and the Blazor frontend references the same project, so its request and response types cannot differ from the API's. A changed DTO can still break a page that uses it, and `dotnet build` shows that, because the `Web` project is in the solution.

## Adding a feature

Every feature is a vertical slice through all four backend projects and the frontend. Follow this order; details for each step are in [conventions.md](.github/skills/theeverythingapp/references/conventions.md). Habits is the reference implementation.

**Backend**

1. `Contracts/Features/{Feature}/`: `{Feature}Dtos.cs` with the request and response records, and the enums they use
2. `Application/Features/{Feature}/`: entities, other enums, `I{Feature}Service.cs`
3. `Infrastructure/Persistence/Configurations/`: one `IEntityTypeConfiguration<T>` per entity
4. `Infrastructure/Persistence/AppDbContext.cs`: add the `DbSet`s
5. `Infrastructure/Features/{Feature}/{Feature}Service.cs`: the implementation
6. `Infrastructure/ServiceCollectionExtension.cs`: register the service as `Scoped`
7. Migration: ask first, then create it with the command in [commands.md](.github/skills/theeverythingapp/references/commands.md)
8. `WebAPI/Features/{Feature}/{Feature}Controller.cs`: the endpoints

**Frontend**

9. `Web/Features/{Feature}/`: a `{Feature}Client` for the endpoints (registered in `Web/Program.cs`), the pages and dialogs using the `Contracts` records, and a link in the navigation drawer in `Web/Layout/MainLayout.razor`. `Web/Features/Habits/` is the reference (see the frontend rules in [conventions.md](.github/skills/theeverythingapp/references/conventions.md#frontend))

**Docs**

10. Update the skill: add the feature to `features.md`, remove it from `roadmap.md`, and record any new rule or decision
11. Update `README.md` if the feature changes how the app is run or used

## Definition of done

A task is finished only when all of these hold. There are no linters, so the build and the tests are the gate.

- `dotnet build` succeeds with no new warnings (if anything under `src/` or `tests/` changed)
- `dotnet test` passes (Docker Desktop must be running for the tests in `Integration/`), and a changed or new rule has tests (see [conventions.md](.github/skills/theeverythingapp/references/conventions.md#tests))
- The skill reflects the change, and `README.md` reflects any change a user can see
- Every file you touched still uses CRLF
- Nothing is committed
- Your final message says what you changed, what you verified and how, and anything you could not verify

Running the app to check a change by hand is allowed but not required. You may start the database container and the API, and call the API. Stop every process you started before you finish. Applying migrations or changing data still needs approval (see [Ask first](#ask-first)).

## CI

[`.github/workflows/backend.yml`](.github/workflows/backend.yml) restores and builds the solution in Release on pushes and pull requests to `main` that touch `src/**`, the workflow file, `nuget.config`, `Directory.Packages.props`, or `Directory.Build.props`. It does not run tests or deploy yet. The Blazor project `src/TheEverythingApp.Web` is in the solution, so the same workflow builds it.

GitHub runners cannot reach the company Artifactory in `nuget.config`, so the restore step runs `dotnet restore --source https://api.nuget.org/v3/index.json`, which replaces the sources from `nuget.config` for that command. Locally, restore still uses Artifactory, because the company network blocks `api.nuget.org`.
