# Biological Microscope Administration Panel

[![CI](https://github.com/RolandoVillavicencio013/biological-microscope-administration-panel/actions/workflows/ci.yml/badge.svg)](https://github.com/RolandoVillavicencio013/biological-microscope-administration-panel/actions/workflows/ci.yml)
![.NET 9](https://img.shields.io/badge/.NET-9.0-512BD4)
![Blazor WASM](https://img.shields.io/badge/Blazor-WebAssembly-512BD4)
![PostgreSQL](https://img.shields.io/badge/PostgreSQL-17-336791)

A management panel for the slide collection of the **Escuela de Biología, Universidad de Costa Rica (UCR)**.
It catalogs the physical microscope slides of a teaching collection (biological groups, boxes,
slides) and up to six microscope images per slide, feeding a virtual microscope used in class.

The UI is in Spanish (it is built for UCR staff); the code and API are in English.

![Slides list](docs/screenshots/slides.jpg)

## Features

- CRUD for **groups → boxes → slides**, with search, box filter and server-side pagination.
- Image upload per slide (max. 6) with drag-and-drop reordering.
- REST API documented with Swagger / OpenAPI.
- Runs three ways from the same codebase:
  - **Web**: a single Docker image where the API also serves the Blazor SPA.
  - **Desktop**: Electron installer for Windows with an embedded PostgreSQL (no Docker needed).
  - **Development**: API and SPA as separate processes with hot reload.

## Tech stack

| Layer | Technology |
|---|---|
| Backend | ASP.NET Core 9 Minimal APIs, EF Core 9, Npgsql |
| Frontend | Blazor WebAssembly, MudBlazor |
| Database | PostgreSQL 17 |
| Tests | xUnit, Moq, EF Core SQLite in-memory (320+ tests) |
| Delivery | Docker, GitHub Actions, Render, Electron |

## Architecture

Both the backend and the frontend follow **Clean Architecture**, each split into its own projects
so dependencies only point inwards:

```
Backend.Api                  → host: config, middleware, migrations, static SPA hosting
Backend.Presentation         → Minimal API endpoints, handlers, DTOs, mappers
Backend.Application          → use-case services
Backend.Domain               → entities, value objects, repository interfaces, domain exceptions
Backend.Infrastructure       → EF Core DbContext, repositories, file storage
Backend.DependencyInjection  → wires all layers together

Frontend                     → Blazor WASM host
Frontend.Presentation        → pages, dialogs, layout, theme
Frontend.Application         → services and DTOs used by the pages
Frontend.Domain              → client-side entities and validation
Frontend.Infrastructure      → typed HTTP client for the API
```

Highlights:

- **Value objects** (`SlideCode`, `BoxNumber`, `ImageOrder`, ...) enforce invariants in the domain
  instead of scattering validation across controllers.
- **Repository interfaces live in the domain**, with both EF Core and in-memory implementations
  (the in-memory ones are used for fast tests).
- The API is served under **`/api`**, so the SPA owns every other route and deep links / page
  reloads work when both are hosted from the same origin.

## Running it

### Full app with Docker (easiest)

```bash
docker compose up --build
```

Open http://localhost:8080. The database starts with a sample collection
(`SeedDemoData=true`). Swagger is at http://localhost:8080/swagger.

### Development

Requirements: .NET 9 SDK and Docker (for PostgreSQL).

```bash
docker compose up -d db
dotnet run --project Backend.Api      # API on http://localhost:5138
dotnet run --project Frontend         # SPA (uses ApiBaseUrl from Frontend/wwwroot/appsettings.json)
```

Migrations run automatically on startup.

### Tests

```bash
dotnet test
```

### Desktop (Windows)

```powershell
./Scripts/build-desktop.ps1
```

Produces an NSIS installer in `Electron/dist` that bundles the API, the SPA and an embedded PostgreSQL.

## Configuration

| Setting | Purpose |
|---|---|
| `ConnectionStrings__DefaultConnection` | Npgsql connection string (`Host=...;Database=...;Username=...;Password=...`) |
| `SeedDemoData` | `true` loads a sample collection when the database is empty |
| `DisableHttpsRedirect` | `true` when TLS is terminated by a proxy or not used (Docker, Electron) |
| `ApiBaseUrl` (frontend) | API origin; empty means "same origin as the SPA" |

## Deployment

`render.yaml` is a [Render](https://render.com) blueprint for the Docker image. Create a PostgreSQL
database (e.g. [Neon](https://neon.tech) free tier or Render Postgres) and set
`ConnectionStrings__DefaultConnection` to it in Npgsql format, adding `SSL Mode=Require`.

Uploaded images are stored on the container's disk. On hosts without a persistent disk (like
Render's free plan) they are lost on redeploy; the catalog data in PostgreSQL is not.

## Team

Built as a team project at the Universidad de Costa Rica by
Rolando Villavicencio, Gabriel Serrano Rojas and Josué Torres.
