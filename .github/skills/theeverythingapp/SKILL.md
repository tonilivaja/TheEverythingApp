---
name: theeverythingapp
description: 'Project context for TheEverythingApp — a personal assistant .NET 10 hobby app (Web API now, Blazor frontend planned). Use when: discussing architecture, adding features, writing code, reviewing decisions, or answering questions about this project. Contains: stack decisions, architecture, implemented features, coding conventions, planned features, and useful commands.'
---

# TheEverythingApp — Project Context

## What This Is
A personal assistant hobby app for tracking habits, training, diet, body status, utility bills, meals, and more. Single user (the owner). Deployed to Azure.

## Stack
- **Backend**: .NET 10 Web API, EF Core + Npgsql (PostgreSQL), JWT auth via httpOnly cookie, Scalar (OpenAPI UI)
- **Frontend**: none at the moment. The React + TypeScript client in `client/` was removed on 2026-12-01; the frontend will be Blazor WebAssembly (standalone, installable as a PWA), served by the API from the same origin, with MudBlazor as the UI component library (see [roadmap.md](./references/roadmap.md#frontend-blazor))
- **Database**: PostgreSQL (Docker locally, Azure Database for PostgreSQL Flexible Server in prod)
- **CI/CD**: GitHub Actions
- **Hosting**: one Azure Container App for the API and the planned Blazor frontend (scale to zero, default Azure host name), Azure Container Registry (images)

## Key References

- [Architecture & project structure](./references/architecture.md)
- [Implemented features](./references/features.md)
- [Coding conventions](./references/conventions.md)
- [Planned features & roadmap](./references/roadmap.md)
- [Useful commands](./references/commands.md)
