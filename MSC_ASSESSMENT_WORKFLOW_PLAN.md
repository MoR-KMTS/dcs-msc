# MSC Persistence Assessment — Detailed Workflow Plan

**Goal:** a small, self-contained .NET 10 / EF Core 10 solution that models the MSC workflow
structure (4 entities) and persists it, hitting all four graded patterns. Build it as **its own
repo**, using `dcs-portal` purely as a reference (never edit `dcs-portal`, never depend on the
`KMTS.*` packages).

> **Scope note (IMPORTANT).** The original brief lists seven items as _optional bonus_. For this
> engagement **every one of them is mandatory** and is therefore a first-class step in this plan, not
> a "drop if short on time" extra:
>
> 1. **CQRS** — `CreateWorkflowDefinition` command + `GetWorkflowDefinitionByCode` query + a simple
>    dispatcher (Step 11).
> 2. **Result pattern** — factory methods return `Result<T>` instead of throwing (Steps 3 & 4).
> 3. **Vertical slicing / feature folders** — organize by feature, not by technical type (Step 1).
> 4. **Seeding** — seed the sample MSC data on startup (Step 12).
> 5. **Minimal API endpoint** — `GET /workflows/{code}` (Step 13).
> 6. **Unit tests** — model-build test asserting schema/concurrency/no-Role-nav (Step 14).
> 7. **Concurrency test** — stale `RowVersion` throws `DbUpdateConcurrencyException` (Step 14).

A quick reference key used throughout — _"portal ref"_ points to the worked example in `dcs-portal`
you can study for that step.

---

## Step 0 — Environment & toolchain prerequisites

**Description.** This machine currently has .NET SDK `8.0.202`, but the brief and the whole platform
require **.NET 10 / C# 13** with **EF Core 10**. Nothing will restore or build until the SDK is in
place. You also need the EF CLI if you choose the migrations route, and a database engine.

**Implementation plan.**

1. Install the **.NET 10 SDK**; verify with `dotnet --info` (confirm a `10.0.x` SDK is listed).
2. Install the EF tools: `dotnet tool install --global dotnet-ef` (or `dotnet tool update`).
3. Choose a database engine (decided in Step 9) and confirm it exists:
   - **SQL Server LocalDB** (recommended on Windows 11): `sqllocaldb info` should list `MSSQLLocalDB`.
   - or **SQLite**: nothing to install (file-based).
4. Pick a `Ulid` NuGet package — use **`Ulid`** by Cysharp (the de-facto standard; it mirrors the
   kernel-style `Ulid` API in `dcs-portal` — `Ulid.NewUlid()`, `Ulid.Parse`).

**Best practices / best implementation.**

- Pin the SDK with a `global.json` (`"sdk": { "version": "10.0.x", "rollForward": "latestFeature" }`)
  at the repo root so the grader's machine resolves the same toolchain — directly supports the
  "builds out of the box" requirement.
- Prefer **SQL Server LocalDB** as primary: it gives a _real_ `rowversion`/`IsRowVersion()` token
  (auto-maintained by the DB), making the concurrency requirement clean and the mandatory concurrency
  test (Step 14) trivially correct. Keep SQLite only as a fallback (it needs manual
  `IsConcurrencyToken()` handling — see Step 7).

---

## Step 1 — Solution & project scaffolding (with vertical slicing)

**Description.** Create the layered solution **and** decide how code is organized inside it. This step
now also delivers mandatory optional item #3 (**vertical slicing / feature folders**). The key idea:
keep the _project_ boundaries the rubric rewards (pure Domain, an interface-based persistence layer),
but organize the _application/presentation code by feature slice_ rather than by technical type
(no `Commands/`, `Queries/`, `Handlers/` type-buckets).

**Implementation plan.**

1. Create repo root, then: `dotnet new sln -n DCS.Msc`
2. Create projects (target framework set centrally in Step 2):
   - `src/DCS.Domain` — `classlib` (pure domain, zero infra deps)
   - `src/DCS.Infrastructure` — `classlib` (EF config, the `IMscDbContext` interface, dispatcher infra)
   - `src/DCS.Host` — `web` (composition root **+ vertical feature slices**)
   - `tests/DCS.Tests` — `xunit` (model-build + concurrency tests — mandatory, Step 14)
3. Wire **project references inward only** (Domain ← Infrastructure ← Host):
   - `DCS.Infrastructure` → references `DCS.Domain`
   - `DCS.Host` → references `DCS.Infrastructure` (and transitively Domain)
   - `DCS.Tests` → references `DCS.Infrastructure` + `DCS.Host`
4. **Vertical-slice folder layout** inside the Host — one folder per feature, each holding everything
   that feature needs (command/query, handler, endpoint mapping, response DTO) side by side:
   ```
   src/DCS.Host/
     Features/
       Workflows/
         CreateWorkflowDefinition/
           CreateWorkflowDefinitionCommand.cs
           CreateWorkflowDefinitionHandler.cs
           CreateWorkflowDefinitionEndpoint.cs
         GetWorkflowDefinitionByCode/
           GetWorkflowDefinitionByCodeQuery.cs
           GetWorkflowDefinitionByCodeHandler.cs
           GetWorkflowDefinitionByCodeEndpoint.cs
           WorkflowDefinitionResponse.cs
     Seeding/
       MscSeeder.cs
     Program.cs
   ```
5. `dotnet sln add` every project.

**Best practices / best implementation.**

- **Why slices live in the Host, not a separate `DCS.Application` project:** the CQRS handlers depend
  on `IMscDbContext`, which (because it exposes `DbSet<>`) must live in Infrastructure. Putting the
  slices in the Host (which already references Infrastructure) keeps dependencies flowing inward and
  avoids an awkward `Application → Infrastructure` reference. This is idiomatic Vertical Slice
  Architecture for a small app. State this rationale in the README.
- **Cohesion over layers:** the whole point of slicing is that everything for "create a workflow"
  lives in one folder, so a reviewer reads one folder to understand one capability. Resist the urge to
  add `Commands/`/`Queries/` sub-buckets inside a slice.
- Keep **Domain pure** and **Infrastructure interface-driven** regardless of slicing — vertical
  slicing changes _code organization_, not the layering rules that earn the 15% structure score.
- Keep the host otherwise _thin_, like `dcs-portal`'s `DCS.Host` (portal ref: `DCS.Host.csproj`
  references only Infrastructure + shared, carries no business logic beyond wiring + slices).

---

## Step 2 — Centralized build & package configuration

**Description.** Reproduce the platform's central configuration so versions are managed in one place
and the build is clean. This is what makes "builds out of the box with pinned EF Core 10" true.

**Implementation plan.**

1. Add **`Directory.Build.props`** at the repo root with shared properties (portal ref:
   `dcs-portal/Directory.Build.props`):
   - `<TargetFramework>net10.0</TargetFramework>`, `<LangVersion>13.0</LangVersion>`
   - `<Nullable>enable</Nullable>`, `<ImplicitUsings>enable</ImplicitUsings>`
   - `<ManagePackageVersionsCentrally>true</ManagePackageVersionsCentrally>`
2. Add **`Directory.Packages.props`** pinning exact versions (portal ref):
   - `Microsoft.EntityFrameworkCore` `10.0.0`, `.Relational` `10.0.0`, and either `.SqlServer 10.0.0`
     or `Microsoft.EntityFrameworkCore.Sqlite 10.0.0`
   - `Microsoft.EntityFrameworkCore.Design 10.0.0` (for migrations)
   - `Ulid` (latest stable)
   - test stack: `xunit`, `Microsoft.NET.Test.Sdk`, `FluentAssertions`, `coverlet.collector`
     (match portal's versions for familiarity)
3. Each `.csproj` then carries `<PackageReference Include="..." />` with **no Version attribute**
   (versions come from the central file).

**Best practices / best implementation.**

- Decide consciously about analyzer strictness. The platform runs `TreatWarningsAsErrors=true`,
  `AnalysisMode=All`, `EnforceCodeStyleInBuild=true`. For a take-home, **turning these on signals you
  write to their standard** and is worth doing — but only enable them once the code compiles cleanly,
  or warnings-as-errors will slow you down mid-build. A reasonable middle ground: enable `Nullable`
  and `EnforceCodeStyleInBuild`, and note in the README you'd flip on full `AnalysisMode=All`.
- Do **not** copy `dcs-portal`'s `<NuGetAudit>false</NuGetAudit>` or any `KMTS.*` package pins —
  those are specific to that host's offline feed and are irrelevant (and confusing) in a
  self-contained submission. Do **not** add `MediatR` (banned by the platform; Step 11 hand-rolls the
  dispatcher instead).

---

## Step 3 — Result pattern primitive (mandatory optional #2)

**Description.** Before the domain, build the small `Result` / `Result<T>` / `Error` types the
factory methods (Step 4) and handlers (Step 11) return instead of throwing for _expected_ failures
(validation, not-found). The platform uses `KMTS.Kernel`'s `Result`/`Error`; since we can't depend on
it, we write a tiny self-contained equivalent in Domain.

**Implementation plan.**

1. In `DCS.Domain/Common/` add:
   - `Error` — a record with `Code` (string) and `Message` (string); plus a few static factory
     helpers (`Error.Validation(...)`, `Error.NotFound(...)`, `Error.None`).
   - `Result` — holds `IsSuccess`/`IsFailure` and an `Error`; static `Result.Success()` /
     `Result.Failure(error)`.
   - `Result<T>` — adds a `Value` accessible only on success; `Result<T>.Success(value)` /
     implicit conversion from `Error`.
2. Decide an access convention: reading `Value` on a failed result throws (programmer error), while
   _expected_ failures are returned as `Failure(error)` — never thrown.

**Best practices / best implementation.**

- Keep it **minimal and immutable** (records / readonly structs). Don't reach for a NuGet Result
  library — a take-home reviewer wants to see you understand the pattern, and a hand-rolled 40-line
  version reads cleanly.
- Use **implicit conversion from `Error` to `Result<T>`** so factories can `return Error.Validation(...)`
  tersely. This mirrors the ergonomics of the kernel `Result` the platform uses.
- Put it in Domain (it's pure, no EF/infra) so both entities and handlers can use it without crossing
  layers.

---

## Step 4 — Domain layer: base `Entity`, the four entities, and the gate primitive

**Description.** Build the pure domain model: a shared `Entity` base providing `Ulid Id` +
`byte[] RowVersion`, the four entities with **encapsulated state** (no public setters), and the
`Primitive` enum. Factory methods return `Result<T>` (from Step 3). This is where the "encapsulated
entities" and "no `Guid`/`int` keys" rules are won.

**Implementation plan.**

1. `Entity.cs` (abstract base, from the brief's starter):
   ```csharp
   public abstract class Entity
   {
       public Ulid Id { get; init; } = Ulid.NewUlid();
       public byte[] RowVersion { get; init; } = [];
   }
   ```
2. `GatePrimitive.cs` — `enum { Sequential, Conditional, NofN, Sla }` (matches
   `ddd/MSC/annexes/gates.yaml`, where primitives are `Sequential`, `Conditional Branching`,
   `N-of-N`, `SLA`).
3. Entities, each inheriting `Entity`, with `private set`/`init` and a **static factory**
   `Create(...)` returning `Result<T>`:
   - `WorkflowDefinition` — `Code`, `Name`, `Version (int)`, `IsActive (bool)`; private
     `List<Stage> _stages` exposed as `IReadOnlyCollection<Stage> Stages`; an `AddStage(...)` method
     (also `Result`-returning).
   - `Stage` — `Number (int)`, `Name`, `Description`; FK-by-navigation upward to definition
     (intra-schema OK); `IReadOnlyCollection<Gate> Gates` + `AddGate(...)`.
   - `Gate` — `Code`, `Name`, `Primitive`, `ApproverCount (int)`, and the cross-context reference
     **`Ulid ApproverRoleId { get; private set; }`** (a bare Ulid — _never_ a `Role` navigation).
   - `Role` — `Code`, `Name`, `Family`. Stands alone; no navigation back into the MSC graph.

**Best practices / best implementation.**

- **Encapsulation:** expose child collections as `IReadOnlyCollection<T>` backed by a private
  `List<T>`; mutate only through intention-revealing methods (`AddStage`, `AddGate`). This is the
  difference between an "anemic model with public setters" (loses points) and a real domain model.
- **Factory + validation via Result:** put invariant checks in `Create` (e.g. `ApproverCount > 0` for
  `NofN`, non-empty `Code`) and **return `Result.Failure(Error.Validation(...))`** for expected
  violations rather than throwing — this is exactly how the Result pattern (Step 3) pays off.
- **Keep the cross-context boundary visible in the type itself:** name it `ApproverRoleId` (a `Ulid`),
  and add an XML doc comment saying _"Reference to Role in a separate bounded context — intentionally
  not a navigation (D-4)."_ Portal ref: the workflow engine keeps `WorkflowRole` separate from the
  definition graph for exactly this reason.
- Domain references **only** the `Ulid` package — no EF Core. Verify by keeping its `.csproj` free of
  any `Microsoft.EntityFrameworkCore` reference.

---

## Step 5 — Infrastructure: the `IMscDbContext` interface (DbContext-by-interface)

**Description.** Define the persistence contract that all consumers depend on. The single most heavily
weighted pattern (25%). Exposes the four `DbSet<>`s plus `SaveChangesAsync`; nothing depends on the
concrete context — including the CQRS handlers from Step 11.

**Implementation plan.**

1. In `DCS.Infrastructure`, create `IMscDbContext.cs` exactly per the brief:
   ```csharp
   public interface IMscDbContext
   {
       DbSet<WorkflowDefinition> WorkflowDefinitions { get; }
       DbSet<Stage> Stages { get; }
       DbSet<Gate> Gates { get; }
       DbSet<Role> Roles { get; }
       Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
   }
   ```
2. Ensure every consumer (CQRS handlers, seeder, endpoints) takes `IMscDbContext` as a
   constructor/parameter dependency — never `AppDbContext`.

**Best practices / best implementation.**

- **Where the interface lives matters.** Put `IMscDbContext` in Infrastructure (it references
  `DbSet<>`, an EF type, so it can't live in pure Domain). The platform does the same (portal ref:
  `AppDbContext` implements `IWorkflowDbContext`, `IAuthorizationDbContext`, etc.).
- Keep the interface **minimal** — only the four sets and `SaveChangesAsync`. Don't leak `Database`,
  `ChangeTracker`, or provider concerns. The narrower the contract, the easier the model-build test.
- This interface is what makes the handlers testable and the `DbContext` swappable; state that in the
  README's architecture note.

---

## Step 6 — Infrastructure: the `Ulid ⇄ string` value conversion

**Description.** Map `Ulid` to `nvarchar(26)` (its 26-char canonical form). The platform registers
this **globally via conventions** — the cleanest approach — rather than repeating it in every config.

**Implementation plan.**

1. Create a `UlidToStringConverter : ValueConverter<Ulid, string>` (`u => u.ToString()`,
   `s => Ulid.Parse(s, null)`). (Portal ref: `AppDbContext.cs` lines 264–286.)
2. Register it once in the concrete context's `ConfigureConventions` (Step 8):
   ```csharp
   configurationBuilder.Properties<Ulid>()
       .HaveMaxLength(26)
       .HaveConversion<UlidToStringConverter>();
   ```
3. (Add a `NullableUlidToStringConverter` only if you introduce a nullable `Ulid?`.)

**Best practices / best implementation.**

- **Convention over repetition:** registering once guarantees _every_ `Ulid` (PKs and the
  `ApproverRoleId` value) is stored as `nvarchar(26)` consistently, and keeps the four config classes
  focused on shape. Strictly better than the per-config converter the brief hints at — call it out in
  the README.
- Use the canonical 26-char string form (not Base64/bytes) so on-disk values are human-readable and
  sortable (portal ref comment at `AppDbContext.cs` lines 204–214).
- Set `HaveMaxLength(26)` alongside the conversion so the column is `nvarchar(26)`, not
  `nvarchar(max)`.

---

## Step 7 — Infrastructure: one `IEntityTypeConfiguration<T>` per entity (+ schema isolation D-4)

**Description.** Four config classes — one per entity — defining schema, keys, concurrency token,
lengths, requiredness, and unique indexes. Where the **schema-isolation (25%)** and **EF
configuration quality (15%)** scores are decided.

**Implementation plan.** Create `Persistence/Configurations/` with `WorkflowDefinitionConfiguration`,
`StageConfiguration`, `GateConfiguration`, `RoleConfiguration`. Each implements
`IEntityTypeConfiguration<T>.Configure(builder)`:

- **Schema + table (all four):** `builder.ToTable("WorkflowDefinitions", "msc")`,
  `("Stages","msc")`, `("Gates","msc")`, `("Roles","msc")`.
- **Key (all four):** `builder.HasKey(x => x.Id);` (conversion is global from Step 6).
- **Concurrency token (all four):**
  - SQL Server: `builder.Property(x => x.RowVersion).IsRowVersion();`
  - SQLite fallback: `builder.Property(x => x.RowVersion).IsConcurrencyToken().IsRowVersion();` — and
    set the value yourself in `SaveChanges` (state this in README).
- **Lengths / requiredness:** `HasMaxLength` + `IsRequired` on every string (`Code` ~32, `Name` ~200,
  `Description` ~1000, `Family` ~64).
- **Unique indexes:** `builder.HasIndex(x => x.Code).IsUnique();` on `WorkflowDefinition` and `Gate`
  (and sensibly `Role.Code`).
- **Intra-schema relationships (allowed):** in `StageConfiguration` / `GateConfiguration`, map
  `WorkflowDefinition → Stage → Gate` with `HasMany`/`WithOne` and FKs — all within `msc`.
- **Cross-context reference (D-4, the rule that gets you the 25%):** in `GateConfiguration`, map
  `ApproverRoleId` as a **plain `Ulid` property** — _no_ `HasOne<Role>()`, _no_ FK to `Roles`.
  Optionally a non-unique index on `ApproverRoleId` for lookups, but never a relational constraint
  crossing to `Role`.

**Best practices / best implementation.**

- **Make D-4 impossible to violate by accident:** since `Role` has no navigation into `Gate` and
  `Gate` has no `Role` property, there's nothing for EF to infer a cross-schema FK from. The
  model-build test in Step 14 proves this automatically.
- **One file per entity, no hand-registration.** Configs are discovered by assembly scan in Step 8.
  Registering them by hand is an automatic deduction.
- **Composite uniqueness where it's semantically right:** `WorkflowDefinition` is really unique by
  `(Code, Version)` since versions coexist. Consider
  `HasIndex(x => new { x.Code, x.Version }).IsUnique()` and note the reasoning.
- Keep configs declarative and business-logic-free; portal ref: `AppDbContext.cs` lines 243–257.

---

## Step 8 — Infrastructure: the concrete `AppDbContext`

**Description.** Implement the single concrete `DbContext` that fulfils `IMscDbContext`, registers the
global Ulid convention, and applies all configs by assembly scan. Lives in Infrastructure to keep the
host thin (portal ref: `AppDbContext` lives in `DCS.Infrastructure`).

**Implementation plan.**

1. `AppDbContext : DbContext, IMscDbContext`:
   ```csharp
   public sealed class AppDbContext : DbContext, IMscDbContext
   {
       public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }
       public DbSet<WorkflowDefinition> WorkflowDefinitions => Set<WorkflowDefinition>();
       public DbSet<Stage> Stages => Set<Stage>();
       public DbSet<Gate> Gates => Set<Gate>();
       public DbSet<Role> Roles => Set<Role>();
   }
   ```
2. Override `ConfigureConventions` to register the Ulid converter (Step 6).
3. Override `OnModelCreating`:
   ```csharp
   protected override void OnModelCreating(ModelBuilder modelBuilder)
   {
       base.OnModelCreating(modelBuilder);
       modelBuilder.ApplyConfigurationsFromAssembly(typeof(GateConfiguration).Assembly);
   }
   ```

**Best practices / best implementation.**

- Expose each set with the **`=> Set<T>()` expression-bodied form** (portal ref: `AppDbContext.cs`
  lines 92, 163).
- Use a **single anchor type** for the assembly scan so all four are found via one call.
- Mark the context `sealed` and keep it free of query/business logic.
- If using migrations, add an `IDesignTimeDbContextFactory<AppDbContext>` so `dotnet ef` can construct
  it without running the host (portal ref: `AppDbContextFactory.cs`).

---

## Step 9 — Host: DI wiring with interface→concrete forwarding

**Description.** Register the concrete context once, then **forward `IMscDbContext` to that same
scoped instance**. Also register the CQRS dispatcher + handlers (from Step 11). The forwarding line is
explicitly graded.

**Implementation plan.**

1. Provider + connection (Step 0 recommendation: SQL Server LocalDB):
   ```csharp
   builder.Services.AddDbContext<AppDbContext>(o =>
       o.UseSqlServer(builder.Configuration.GetConnectionString("Msc")));
   builder.Services.AddScoped<IMscDbContext>(sp => sp.GetRequiredService<AppDbContext>());
   ```
2. Connection string in `appsettings.json`
   (`"ConnectionStrings": { "Msc": "Server=(localdb)\\MSSQLLocalDB;Database=DcsMsc;Trusted_Connection=True;..." }`).
3. Register the dispatcher + the command/query handlers (Step 11) — e.g. an
   `AddMscApplication()` extension that scans the Host assembly for handlers.
4. Mirror the platform's clean composition with an `AddMscPersistence(...)` extension in
   Infrastructure (portal ref: `DcsPersistenceExtensions.cs`) so `Program.cs` stays a few lines.

**Best practices / best implementation.**

- The forwarding registration **must resolve the same scoped object** — use
  `sp => sp.GetRequiredService<AppDbContext>()`, not `AddScoped<IMscDbContext, AppDbContext>()` (the
  latter creates a _second_ instance, breaking unit-of-work atomicity). Exactly what the rubric checks.
- Keep the provider choice inside the Infrastructure extension so the host stays provider-agnostic
  (platform ADR-020 thin-host principle).
- Read the connection string from configuration, never hard-code it.

---

## Step 10 — Infrastructure: the CQRS dispatcher abstraction (mandatory optional #1, part 1)

**Description.** Build the **simple hand-rolled dispatcher** that routes commands/queries to their
handlers. The platform bans MediatR (`.claude/AGENTS.md`: "no MediatR ever"; `PortalBoundaryTests.cs`
fails the build on a `MediatR` reference), so we write a tiny `ISender`-style dispatcher ourselves.

**Implementation plan.**

1. In `DCS.Infrastructure` (or a small `DCS.Application` if you prefer; Host-resident is fine too),
   define the contracts:
   - `IRequest<TResponse>` (marker), `ICommand<TResponse> : IRequest<TResponse>`,
     `IQuery<TResponse> : IRequest<TResponse>`.
   - `IRequestHandler<TRequest, TResponse>` with `Task<TResponse> Handle(TRequest, CancellationToken)`.
   - `ISender` with `Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken)`.
2. Implement `Sender : ISender` that resolves the matching handler from `IServiceProvider` (by
   constructing the closed `IRequestHandler<,>` type) and invokes it.
3. Register `ISender` + all handlers in DI (Step 9).

**Best practices / best implementation.**

- Keep responses as `Result<T>` (Step 3) so the command/query pipeline communicates expected failures
  without exceptions.
- Resolve handlers via the DI container (`GetRequiredService`) rather than reflection-instantiating —
  it keeps handler dependencies (like `IMscDbContext`) injected normally.
- This mirrors the platform's "source-generated `ISender`" intent at a hand-written scale; mention in
  the README that you deliberately avoided MediatR to match the platform constraint.

---

## Step 11 — Host: the command + query feature slices (mandatory optional #1, part 2)

**Description.** Implement the two required CQRS features as **vertical slices** (Step 1 layout): a
`CreateWorkflowDefinition` command and a `GetWorkflowDefinitionByCode` query, each with its handler in
the same folder. The seeder (Step 12) and the endpoint (Step 13) both go through these.

**Implementation plan.**

1. `Features/Workflows/CreateWorkflowDefinition/`:
   - `CreateWorkflowDefinitionCommand` — a record carrying the definition + stages + gates input
     (code, name, version, and nested stage/gate data).
   - `CreateWorkflowDefinitionHandler : IRequestHandler<CreateWorkflowDefinitionCommand, Result<Ulid>>`
     — builds the aggregate via the **domain factories** (Step 4), short-circuits on any
     `Result.Failure`, adds to `IMscDbContext.WorkflowDefinitions`, calls `SaveChangesAsync`, returns
     `Result<Ulid>.Success(id)`.
2. `Features/Workflows/GetWorkflowDefinitionByCode/`:
   - `GetWorkflowDefinitionByCodeQuery(string Code)`.
   - `WorkflowDefinitionResponse` (record DTO: definition + stages + gates).
   - `GetWorkflowDefinitionByCodeHandler : IRequestHandler<..., Result<WorkflowDefinitionResponse>>`
     — queries via `IMscDbContext` with `AsNoTracking()` + `Include(Stages.Gates)`, projects to the
     DTO, returns `Result.Failure(Error.NotFound(...))` when absent.

**Best practices / best implementation.**

- Handlers depend on **`IMscDbContext`** (not `AppDbContext`) — reinforcing the 25% pattern through
  the application layer too.
- Commands **go through the domain factories**, so all invariants are enforced in one place and the
  Result pattern flows end-to-end (factory → handler → caller).
- Keep each slice self-contained (command/query + handler + DTO + endpoint in one folder) — that is
  the vertical-slicing deliverable in action.
- Project queries straight to the response DTO in the `Select` to avoid over-fetching and cycles.

---

## Step 12 — Host: schema creation + sample MSC seeding (mandatory optional #4)

**Description.** Create the schema and seed the real MSC sample data on startup — which also serves as
the required "write+read at least one `WorkflowDefinition` with its Stages and Gates" proof.

**Implementation plan.**

1. **Schema strategy — choose one:**
   - **EF Migrations (recommended):** `dotnet ef migrations add InitialCreate` (output into
     Infrastructure), then run `db.Database.MigrateAsync()` at startup in Development (portal ref:
     `DcsPersistenceExtensions.ApplyDcsMigrationsAsync` + `Program.cs` lines 30–43). Produces an
     inspectable migration showing the `msc` schema and `nvarchar(26)` keys.
   - **`EnsureCreatedAsync()`:** simplest, zero CLI; acceptable per the brief.
2. **Seeder** (`Seeding/MscSeeder.cs`) — idempotent; if `WorkflowDefinitions` is empty, build the MSC
   graph from `ddd/MSC/annexes/gates.yaml` **by sending the `CreateWorkflowDefinition` command through
   `ISender`** (so seeding exercises the CQRS path):
   - Definition `MSC` v1 active; Stage 1 → `MSC-G02` (Conditional, 1); Stage 2 → `MSC-G03` (NofN, 5),
     `MSC-G04` (NofN, 3); Stage 3 → `MSC-G06` (Sla, 1); Roles `POW-4`, `DCM`, `CTL`. Wire each gate's
     `ApproverRoleId` to the seeded role's `Ulid`.
3. Read it back (log the loaded definition + stage/gate counts) to prove the round-trip.

**Best practices / best implementation.**

- **Seed through the command/factories**, not by setting properties — proves the whole write path
  (CQRS → domain → persistence) works.
- Make seeding **idempotent** (guard on "already seeded") so repeated `dotnet run` won't duplicate.
- Build the seed from the documented `gates.yaml` values for faithful, traceable sample data.
- If using migrations, only auto-apply in Development; document `dotnet ef database update` for manual
  graders.

---

## Step 13 — Host: minimal API read endpoint (mandatory optional #5)

**Description.** A `GET /workflows/{code}` endpoint returning the definition + its stages + gates,
routed through the `GetWorkflowDefinitionByCode` query.

**Implementation plan.**

1. In `GetWorkflowDefinitionByCodeEndpoint.cs`, map `GET /workflows/{code}` to a handler that injects
   `ISender`, sends the query, and translates the `Result`:
   - success → `Results.Ok(response)`
   - `Error.NotFound` → `Results.NotFound()`
2. Register the endpoint mapping in `Program.cs` (or a `MapWorkflowEndpoints()` extension keeping
   slices self-registering).

**Best practices / best implementation.**

- **Project to a DTO** (the `WorkflowDefinitionResponse` record) — never serialize EF entities.
- Translate `Result` → HTTP status centrally (a small `result.ToHttpResult()` helper) so every
  endpoint maps errors consistently.
- Endpoint depends on `ISender` only — it knows nothing about EF or the DbContext, demonstrating the
  full interface/CQRS separation.

---

## Step 14 — Tests: model-build + concurrency (mandatory optionals #6 & #7)

**Description.** Two targeted tests that _prove_ the graded patterns hold, mirroring the platform's
NetArchTest discipline (portal ref: `PortalBoundaryTests.cs`). Both are mandatory here.

**Implementation plan.**

1. **Model-build test** (no database — build the model with in-memory/SQLite options, inspect
   `context.Model`):
   - Every entity type's schema is `"msc"`.
   - Every entity has a `RowVersion` property flagged as a concurrency token.
   - **No** entity declares a `Role` navigation and there is **no** FK from `Gate` to `Role`.
   - Every key property is the `Ulid`-backed `Id` mapped to `nvarchar(26)` (string, max length 26).
2. **Concurrency test** (LocalDB or a SQLite file): load an entity in two contexts, save a change in
   one, then save a stale-`RowVersion` change in the other and assert `DbUpdateConcurrencyException`.
3. (Optional but cheap to add: a handler test sending `CreateWorkflowDefinition` then
   `GetWorkflowDefinitionByCode` against an in-memory provider to cover the CQRS path.)

**Best practices / best implementation.**

- The model-build test iterates **all** entity types from `context.Model.GetEntityTypes()` and asserts
  generically, so it keeps protecting you as the model grows (exactly how `PortalBoundaryTests` loops
  generically).
- On **SQL Server**, `IsRowVersion()` makes the concurrency test work with zero extra code. On
  **SQLite**, you must manually mutate `RowVersion` on save — note this (the strongest argument for
  LocalDB).
- Use `FluentAssertions` + `xunit` (the platform's stack) for readable failures.

---

## Step 15 — README & repository delivery

**Description.** The README is a graded deliverable. It must let a grader run the app in one shot and
list every optional item you delivered (all seven) with reasoning.

**Implementation plan.** Write `README.md` covering:

1. **Run instructions:** prerequisites (.NET 10 SDK, LocalDB), `dotnet restore`,
   `dotnet run --project src/DCS.Host`, the exact connection string, and (if migrations)
   `dotnet ef database update`.
2. **Provider choice** (LocalDB vs SQLite) and **how you handled `RowVersion`** for that provider.
3. **Architecture notes:** the four required patterns _plus_ the seven delivered optionals — CQRS
   (hand-rolled dispatcher, no MediatR — and why), Result pattern, vertical slicing (and why slices
   live in the Host), seeding, endpoint, model-build + concurrency tests.
4. **"With more time"** section (e.g. full `AnalysisMode=All`, validation behaviors in the dispatcher
   pipeline, integration tests, more invariants).

**Best practices / best implementation.**

- Lead with a 30-second "clone → run" block.
- Tie each architecture note back to a rubric heading or a named optional item — make grading trivial.
- Initialize git, commit in logical increments (scaffold → result → domain → infra → CQRS → host →
  seed → endpoint → tests → docs). Confirm a clean `dotnet build` (zero warnings) and `dotnet test`
  (all green) _before_ the final commit — never claim a passing build you haven't observed.

---

## Step 16 — Final verification gate

**Description.** Prove the whole thing builds and runs from a clean state (platform verify-before-report
discipline, `.claude/AGENTS.md` §6).

**Implementation plan.**

1. `dotnet build` → 0 warnings, 0 errors.
2. `dotnet test` → all pass (model-build + concurrency + CQRS path).
3. `dotnet run --project src/DCS.Host` → schema created, MSC seeded via the command, then
   `GET /workflows/MSC` returns the definition with 3 stages and 4 gates.
4. Fresh-clone smoke test: clone into a temp dir and repeat 1–3 to confirm "out of the box."

**Best practices / best implementation.**

- Treat warnings as errors during this final pass even if relaxed earlier.
- Capture the run output (seeded read-back / endpoint response) into the README as evidence.

---

## Dependency order (build sequence)

```
0 Env → 1 Scaffold+slices → 2 Build config → 3 Result → 4 Domain → 5 Interface
→ 6 Ulid converter → 7 Configs (D-4) → 8 AppDbContext → 9 DI forwarding
→ 10 Dispatcher → 11 CQRS slices → 12 Schema+Seed → 13 Endpoint → 14 Tests
→ 15 README → 16 Verify
```

All sixteen steps are in scope — none are droppable, because the seven previously-"optional" items are
mandatory for this engagement. If genuinely time-boxed, the _order above_ is also the safe degrade
order from the end: a partially-finished Step 14/13 still leaves a working, well-architected app — but
the goal is to complete all sixteen.

---

## Rubric → step traceability

| Rubric area              | Weight | Covered by            |
| ------------------------ | -----: | --------------------- |
| DbContext-by-interface   |    25% | Steps 5, 8, 9, 11     |
| Schema isolation (D-4)   |    25% | Steps 4, 7            |
| Ulid + concurrency       |    20% | Steps 4, 6, 7         |
| EF configuration quality |    15% | Steps 7, 8            |
| Code quality & structure |    15% | Steps 1, 2, 3, 15, 16 |

## Mandatory optional-item traceability

| Optional item (now mandatory)                | Covered by              |
| -------------------------------------------- | ----------------------- |
| CQRS (command + query + dispatcher)          | Steps 10, 11            |
| Result pattern                               | Steps 3, 4, 11          |
| Vertical slicing / feature folders           | Step 1 (+ Steps 11, 13) |
| Seeding sample MSC data on startup           | Step 12                 |
| Minimal API endpoint `GET /workflows/{code}` | Step 13                 |
| Unit tests (model-build)                     | Step 14                 |
| Concurrency test (stale RowVersion)          | Step 14                 |

## Automatic-deduction guardrails

- No `Guid`/`int` primary keys → enforced in Step 4 (`Ulid Id` only).
- No `Role` navigation / cross-schema FK → enforced in Steps 4 & 7, proven in Step 14.
- No second `DbContext` → single `AppDbContext` in Step 8.
- No hand-registered configs → `ApplyConfigurationsFromAssembly` in Step 8.
- No `MediatR` → hand-rolled dispatcher in Step 10 (matches platform ban).
