# DCS.Msc — MSC Workflow Persistence

A small, self-contained **.NET 10 / EF Core 10** solution that models the **MSC (Maintaining
Snags Class A Guide List)** commissioning workflow structure and persists it. Built as an
architecture assessment: the focus is the persistence layer's structure, not feature count.

## Quick start (clone → run)

**Prerequisites:** .NET 10 SDK and SQL Server LocalDB (ships with Visual Studio / the SQL Server
Express LocalDB installer). The SDK is pinned in `global.json`.

```bash
dotnet restore
dotnet run --project src/DCS.Host
```

On startup (Development) the app **creates the database, applies the EF migration, and seeds the
sample MSC data**, logging:

```
Seeded and read back 'MSC' v1: 3 stages, 4 gates.
```

Then query it (in a second terminal; note the port from the console, default `5223`):

```bash
curl http://localhost:5223/workflows/MSC      # 200 + definition with stages & gates
curl -i http://localhost:5223/workflows/NOPE  # 404 Not Found
```

Run the tests:

```bash
dotnet test
```

### Database / provider

- **Provider:** SQL Server **LocalDB**. Connection string `ConnectionStrings:Msc` in
  `src/DCS.Host/appsettings.json` — change it there to point at another SQL Server.
- **Schema:** applied via **EF Core Migrations** (`InitialCreate`), auto-applied on startup in
  Development. To apply manually:
  `dotnet ef database update --project src/DCS.Infrastructure --startup-project src/DCS.Host`.
- **Concurrency (`RowVersion`):** LocalDB gives a real, DB-maintained `rowversion` token via
  `IsRowVersion()` — no manual handling. (On SQLite you'd instead mark it `IsConcurrencyToken()`
  and set the value yourself on save; LocalDB was chosen to keep this clean.)

## Architecture

Layering is strictly inward — **Domain ← Infrastructure ← Host** — with the application/presentation
code organized by **vertical feature slice** rather than by technical type.

```
src/DCS.Domain          Pure domain (entities, Result/Error). No EF dependency.
src/DCS.Infrastructure  IMscDbContext, AppDbContext, EF configs, Ulid converter, CQRS dispatcher.
src/DCS.Host            Composition root + feature slices + seeding.
  Features/Workflows/
    CreateWorkflowDefinition/    command + handler
    GetWorkflowDefinitionByCode/ query + handler + endpoint + response DTO
  Seeding/MscSeeder.cs
tests/DCS.Tests         Model-build + concurrency tests.
```

### Required patterns (rubric)

| Area | How it's delivered |
| --- | --- |
| **DbContext-by-interface (25%)** | `IMscDbContext` (Infrastructure) exposes the four `DbSet<>`s + `SaveChangesAsync`. `AppDbContext` implements it. DI **forwards** the interface to the same scoped instance: `AddScoped<IMscDbContext>(sp => sp.GetRequiredService<AppDbContext>())`. Every consumer (handlers, seeder, endpoint) depends on the interface — never the concrete type. |
| **Schema isolation / D-4 (25%)** | All four entities map to the **`msc`** schema. `Gate.ApproverRoleId` is a bare `Ulid` value — **no** `Role` navigation, **no** cross-schema FK. The only foreign keys are intra-context (`Gate → Stage → WorkflowDefinition`). Enforced by the entity shapes and proven by `ModelBuildTests`. |
| **Ulid + concurrency (20%)** | `Ulid` primary keys (no `Guid`/`int`), stored as **`nvarchar(26)`** via a global `ConfigureConventions` registration. `RowVersion` is a SQL Server `rowversion` concurrency token. |
| **EF configuration quality (15%)** | One `IEntityTypeConfiguration<T>` per entity, applied via `ApplyConfigurationsFromAssembly` (no hand-registration). Explicit `HasMaxLength`/`IsRequired`; unique indexes on `(Code, Version)`, `Gate.Code`, `Role.Code`, `(WorkflowDefinitionId, Number)`; the `Primitive` enum stored as a readable string; query-splitting behavior set explicitly. |
| **Code quality & structure (15%)** | Inward layering, encapsulated entities (private setters, read-only child collections, static factory methods), central package management, zero-warning build. |

### Optional items — all seven delivered

1. **CQRS** — a hand-rolled `ISender` dispatcher (`Send` resolves the handler from DI via reflection)
   with a `CreateWorkflowDefinition` command and a `GetWorkflowDefinitionByCode` query.
   **No MediatR** — the platform bans it, so the dispatcher is written by hand (~40 lines).
2. **Result pattern** — `Result` / `Result<T>` / `Error` in Domain. Factory methods and handlers
   return `Result` for *expected* failures (validation, not-found) instead of throwing; an implicit
   `Error → Result<T>` conversion keeps factories terse.
3. **Vertical slicing** — one folder per feature holding command/query + handler + endpoint + DTO.
   Slices live in the **Host** (not a separate `Application` project) because handlers depend on
   `IMscDbContext`, which lives in Infrastructure — keeping dependencies flowing inward.
4. **Seeding** — `MscSeeder` seeds the Roles directly, then persists the workflow **through the
   `CreateWorkflowDefinition` command** (so seeding exercises the full CQRS → domain → persistence
   path). Idempotent (guards on existing data).
5. **Minimal API endpoint** — `GET /workflows/{code}` routes through the query via `ISender`,
   projects to a DTO, and translates `Result` → HTTP (`200`/`404`). Depends only on `ISender`.
6. **Unit tests (model-build)** — asserts, across *all* entities, the `msc` schema, the `RowVersion`
   concurrency token, `nvarchar(26)` Ulid keys, and **no `Role` navigation / no FK to `Role`**.
7. **Concurrency test** — proves a stale `RowVersion` throws `DbUpdateConcurrencyException`.

## With more time

- Turn on the platform's strictest gate: `AnalysisMode=All` + `TreatWarningsAsErrors`.
- Add a validation behavior to the dispatcher pipeline (cross-cutting, pre-handler).
- A `POST /workflows` create endpoint and integration tests covering the CQRS write path.
- Auto-scan the Host assembly to register handlers instead of registering them explicitly.
- Richer domain invariants (gate-code format, contiguous stage numbering).
- A SQLite provider option for zero-install runs.

## Tech stack

.NET 10, C# 13, EF Core 10, SQL Server LocalDB, Cysharp `Ulid`, xUnit. Package versions are pinned
centrally in `Directory.Packages.props`; build settings in `Directory.Build.props`.
