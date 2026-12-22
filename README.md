# Virtual Microscope and Administration Panel

[![CI](https://github.com/josuetorressibaja/biological-microscope-administration-panel/actions/workflows/ci.yml/badge.svg)](https://github.com/josuetorressibaja/biological-microscope-administration-panel/actions/workflows/ci.yml)
![.NET 9](https://img.shields.io/badge/.NET-9.0-512BD4)
![Blazor](https://img.shields.io/badge/Blazor-SSR%20%2B%20WebAssembly-512BD4)
![PostgreSQL](https://img.shields.io/badge/PostgreSQL-17-336791)

A **virtual microscope** that runs in the browser, and the **panel** a laboratory uses to feed it. It is
modeled on the teaching slide collection of the Escuela de Biología, Universidad de Costa Rica (UCR):
the lab catalogs its physical slides (groups, boxes, slides), uploads up to six images of each and
publishes them, and anyone can then put them under the microscope.

| Address | What it is | Who it is for |
|---|---|---|
| `/` | Virtual microscope: public catalog and viewer | Students, no account needed |
| `/acerca` | What the project is and how it is built | Visitors |
| `/admin` | Administration panel | Laboratory staff |
| `/swagger` | REST API documentation | Developers |

The UI is in Spanish; the code and API are in English. This is an academic portfolio project, not an
official UCR site.

![Virtual microscope: Spirogyra at 40x, measured with the ruler](docs/screenshots/microscope.jpg)

| Public catalog | Administration panel |
|---|---|
| ![Catalog](docs/screenshots/catalog.jpg) | ![Slides list](docs/screenshots/slides.jpg) |
| **Practice mode** | **Pointing out structures** |
| ![Practice: point at the macronucleus](docs/screenshots/practice.jpg) | ![Annotation editor](docs/screenshots/annotations.jpg) |

**Live class**: the teacher's microscope, and a student's phone following it.

![Live class: teacher and student](Microscope.Web/wwwroot/live-class.webp)

**Usage**: what the lab learns about the slides it publishes (made-up numbers).

![Usage page](docs/screenshots/usage.jpg)

## Features

### Virtual microscope

- **Objective revolver** (4x, 10x, 40x, 100x): changing objective stays on the same spot of the
  specimen, using each image's calibration.
- **Coarse and fine focus** with a depth of field that shrinks as magnification grows, and a practice
  mode that loses the focus so the student has to find it. Focus is simulated with blur.
- **Scale bar and ruler** in micrometers, lamp and diaphragm, eyepiece view, full screen, touch gestures.
- **Structures** pointed out by the lab: a layer with their names, a **guided tour**, and a **practice
  mode** ("point at the heterocyst") that says what the student pointed at instead and keeps score.
- **Live classes**: students join with a six-character code, without an account, and their microscopes
  follow the teacher's: slide, objective, position, zoom and structures. They can explore on their own and
  come back.
- **Links to an exact view**: the address always holds the slide, objective, position and zoom.
- Server-rendered catalog with search and filters that work without JavaScript.

### Administration panel and API

- CRUD for **groups → boxes → slides**, with search, box filter and server-side pagination.
- Image upload per slide (max. 6) with drag-and-drop reordering.
- **Microscopy metadata**: stain per slide; objective (4x, 10x, 40x, 100x) and calibration (µm/px) per image.
- **Background image pipeline**: uploads return at once; a worker generates a thumbnail and a Deep
  Zoom tile pyramid with libvips, and the panel shows each image's progress, with a retry if it fails.
- **Image storage** on local disk or in a private S3-compatible bucket (Cloudflare R2, MinIO).
- **Annotations**: click on an image to point out a structure, name it and explain it. The list order is
  the tour order.
- **Start a live class** on any published slide, as an admin or a guest.
- **Usage**: slides opened per day, most used objectives, and which published slides nobody opens. Only
  daily totals are stored: no accounts, addresses or cookies.
- **Draft / published slides**, and an anonymous, cached **public API** that exposes only the
  published ones, for the virtual microscope.
- **Authentication and roles**: JWT bearer tokens issued by ASP.NET Core Identity. *Admins* can
  edit; *viewers* can only browse. A "sign in as guest" button gives read-only access for demos.
- REST API documented with Swagger / OpenAPI (with an *Authorize* button for the token).
- Runs three ways from the same codebase:
  - **Web**: a single Docker image where the API also serves the microscope and the panel.
  - **Desktop**: Electron installer for Windows with an embedded PostgreSQL (no Docker needed).
  - **Development**: API and SPA as separate processes with hot reload.

## Tech stack

| Layer | Technology |
|---|---|
| Backend | ASP.NET Core 9 Minimal APIs, EF Core 9, Npgsql, ASP.NET Core Identity, JWT |
| Images | NetVips (libvips), `BackgroundService` + Channels, AWS SDK for S3 / Cloudflare R2 |
| Microscope | Blazor Web App (static SSR + interactive WebAssembly), OpenSeadragon through JS interop |
| Live classes | SignalR (typed hub on the server, .NET client in WebAssembly) |
| Panel | Blazor WebAssembly, MudBlazor |
| Database | PostgreSQL 17 |
| Tests | xUnit, Moq, EF Core SQLite in-memory, bUnit, WebApplicationFactory + Testcontainers (over 600 tests) |
| Observability | OpenTelemetry (traces, metrics, logs over OTLP), .NET Aspire for development |
| Delivery | Docker, GitHub Actions, Render, Electron |

## Architecture

Both the backend and the panel (`Frontend.*`) follow **Clean Architecture**, each split into its own projects
so dependencies only point inwards:

```
Backend.Api                  → host: config, middleware, migrations, hosting of both sites
Backend.Presentation         → Minimal API endpoints, handlers, DTOs, mappers
Backend.Application          → use-case services
Backend.Domain               → entities, value objects, repository interfaces, domain exceptions
Backend.Infrastructure       → EF Core DbContext, repositories, file storage, image worker, Identity + JWT
Backend.DependencyInjection  → wires all layers together

Microscope.Web               → public pages rendered on the server: catalog, slide page
Microscope.Client            → WebAssembly viewer: optics (pure C#), component, OpenSeadragon wrapper

AppHost                      → .NET Aspire: the whole system for development

Frontend                     → Blazor WASM host of the panel
Frontend.Presentation        → pages, dialogs, layout, theme
Frontend.Application         → services and DTOs used by the pages
Frontend.Domain              → client-side entities and validation
Frontend.Infrastructure      → typed HTTP client for the API, token handler, session storage
```

Highlights:

- **Value objects** (`SlideCode`, `BoxNumber`, `ImageOrder`, ...) enforce invariants in the domain
  instead of scattering validation across controllers.
- **Repository interfaces live in the domain**, with both EF Core and in-memory implementations
  (the in-memory ones are used for fast tests).
- **Authorization is enforced by the API**: every `/api` route outside `/api/public` requires a signed-in user, and
  every write requires the `Admin` role (`401` / `403` otherwise). The SPA only hides the buttons a
  viewer can't use. Login is rate limited (10/min per IP) and accounts lock after 5 failed attempts.
- **The public API uses Output Caching** (`/api/public/collection`, `/api/public/slides/{id}`).
  Any catalog write evicts the cache by tag, so publishing or editing a slide shows up right away.
- **The image queue is the database.** A channel only wakes the worker, so an upload interrupted by a
  restart resumes on the next start, and an image that keeps crashing it is given up after 3 attempts.
- **Deletes never orphan files.** Deleting an image, slide, box or group records its files for removal
  in the same transaction (outbox pattern); the worker then clears them from storage.
- **Files are served by the API** under `/media/{id}/...`, so drafts stay private: thumbnails and tiles
  of published slides are public and cacheable by a CDN for one hour, and everything else needs a
  short-lived media token that only works for images.
- **Leading a live class takes a key, not the code.** The panel opens the teacher's microscope with the key
  after the `#`, which browsers don't send to the server, and the page removes it from the address at once.
- **Class updates carry the whole state and a version**, so a late or repeated message can't undo a newer
  one, and joining halfway or reconnecting needs no special case. The teacher's view is sent at most ten
  times per second. Classes live in memory: a restart ends them, and running more than one instance would
  need a shared store and a SignalR backplane.
- **One trace follows an image from upload to first view.** The upload's trace context is stored with the
  image, so the background processing and the first time someone opens it in the microscope join the same
  trace, even days and restarts later.
- **Usage is counted with atomic upserts**, so a whole class opening a slide at once loses no counts. The
  endpoint is anonymous and only accepts published images; the numbers are a guide, not an audited figure.
- **The optics and lessons are plain C#** (scale, ruler, focus, stage position, tour, practice) and unit tested. The
  JavaScript module only moves the image and reports what is on screen.
- **One host, no CORS**: the API lives under `/api`, the panel under `/admin` and the microscope at the
  root, so deep links and page reloads work in all of them and one free instance runs everything.

## Running it

### Full app with Docker (easiest)

```bash
docker compose up --build
```

Open http://localhost:8080 for the microscope and http://localhost:8080/admin for the panel. The
database starts with a sample collection (`SeedDemoData=true`). Its images are **synthetic**: they are
drawn to scale by `Scripts/generate_demo_images.py`, they are not photographs.

Local test accounts (defined in `docker-compose.yml` and `appsettings.Development.json`):

| Role | Email | Password |
|---|---|---|
| Admin | `admin@biomicroscopio.local` | `Admin1234` |
| Viewer | `visitante@biomicroscopio.local` | `Visitante1234` (or use *Entrar como visitante*) |

### Development

Requirements: .NET 9 SDK and Docker.

```bash
dotnet run --project AppHost
```

[.NET Aspire](https://aspire.dev) starts PostgreSQL, MinIO, the API with the microscope
(http://localhost:5138) and the panel (http://localhost:5200/admin/), loads the sample collection, and
prints the link to its dashboard, with the logs, metrics and traces of everything:

![Trace of an image upload and its processing](docs/screenshots/trace.jpg)

Or start only what you need, storing the images on disk:

```bash
docker compose up -d db
dotnet run --project Backend.Api      # API and microscope on http://localhost:5138
dotnet run --project Frontend         # panel, under /admin/ (uses ApiBaseUrl from Frontend/wwwroot/appsettings.json)
```

Migrations run automatically on startup.

### Tests

```bash
dotnet test
```

- **Unit tests** (`*.Tests.Unit`): domain rules, services, handlers, repositories on in-memory SQLite,
  the optics, and the viewer component with bUnit.
- **Integration tests** (`Backend.Api.Tests.Integration`): boot the whole API with
  `WebApplicationFactory` against a throwaway PostgreSQL 17 container (Testcontainers), and test it
  over HTTP: authentication, the role matrix, catalog CRUD, cascades, the public API and its cache, the
  microscope pages, and the image pipeline from upload to cleanup, both on local disk and on an S3 bucket (MinIO container).
  They need Docker running.

### Desktop (Windows)

```powershell
./Scripts/build-desktop.ps1
```

Produces an NSIS installer in `Electron/dist` that bundles the API, the panel, the microscope and an embedded PostgreSQL.
On first launch it creates a local admin account (`admin@biomicroscopio.local` / `Admin1234`, or the
values of the `Auth__Admin__Email` / `Auth__Admin__Password` environment variables).

## Configuration

| Setting | Purpose |
|---|---|
| `ConnectionStrings__DefaultConnection` | Npgsql connection string (`Host=...;Database=...;Username=...;Password=...`) |
| `SeedDemoData` | `true` loads a sample collection when the database is empty, and restores its images if storage lost them |
| `DisableHttpsRedirect` | `true` when TLS is terminated by a proxy or not used (Docker, Electron) |
| `Jwt__Key` | Token signing key, at least 32 bytes. If unset a random key is used and sessions end on restart |
| `Storage__S3__ServiceUrl`, `Storage__S3__Bucket`, `Storage__S3__AccessKey`, `Storage__S3__SecretKey` | S3-compatible bucket for images. Set all four, or none to use the local disk (`wwwroot/uploads`) |
| `Auth__Admin__Email`, `Auth__Admin__Password` | Admin account created on startup if it doesn't exist |
| `Auth__DemoViewer__Email`, `Auth__DemoViewer__Password` | Read-only account; enables the *Entrar como visitante* button |
| `OTEL_EXPORTER_OTLP_ENDPOINT` | Where to send traces, metrics and logs. Unset, nothing is collected. The other standard `OTEL_*` variables apply too |
| `ApiBaseUrl` (frontend) | API origin; empty means "same origin as the panel" |

## Deployment

`render.yaml` is a [Render](https://render.com) blueprint for the Docker image. Create a PostgreSQL
database (e.g. [Neon](https://neon.tech) free tier or Render Postgres) and set
`ConnectionStrings__DefaultConnection` to it in Npgsql format, adding `SSL Mode=Require`.
Render asks for the admin email and password when the blueprint is created, and generates the
JWT key and the demo viewer's password itself. On the free plan the service sleeps when idle, so the
first visit after a while takes up to a minute to load.

Without a bucket, images are stored on the container's disk. On hosts without a persistent disk (like
Render's free plan) they are lost on redeploy; the catalog data in PostgreSQL is not. To keep them,
create a [Cloudflare R2](https://developers.cloudflare.com/r2/) bucket (it can stay private), an API
token with *Object Read & Write* on it, and set the `Storage__S3__*` variables. The service URL is
`https://<ACCOUNT_ID>.r2.cloudflarestorage.com`.

## Credits

The viewer uses [OpenSeadragon](https://openseadragon.github.io/) (BSD-3-Clause).

## Team

Built as a team project at the Universidad de Costa Rica by
Rolando Villavicencio, Gabriel Serrano Rojas and Josué Torres.
