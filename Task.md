## Overview

Build a small, self-contained .NET 10 application that models the **MSC (Maintaining Snags Class A Guide List)** commissioning workflow and persists it with EF Core 10.

This is an **architecture assessment**, not a feature race. We care far more about _how_ you structure the persistence layer than about how many features you ship. A correct, clean implementation of the four required patterns scores higher than a large app that ignores them.

**Time budget:** ~4–6 hours. If you run out of time, ship what works and note what you'd do next.

---

## Domain background (everything you need to know)

MSC is a workflow that maintains a versioned list of "Class A" snags (defects serious enough to block energization). You only need to model its **structure**, not run it.

A **Workflow Definition** has ordered **Stages**. Each Stage has one or more **Gates** (decision/approval checkpoints). Stages and Gates are performed by **Roles**.

For this assessment, model these four entities:

| Entity               | Key fields                                                                                                                      | Relationships                                                 |
| -------------------- | ------------------------------------------------------------------------------------------------------------------------------- | ------------------------------------------------------------- |
| `WorkflowDefinition` | `Code` (e.g. `"MSC"`), `Name`, `Version` (int), `IsActive` (bool)                                                               | has many `Stage`                                              |
| `Stage`              | `Number` (int), `Name`, `Description`                                                                                           | belongs to one `WorkflowDefinition`; has many `Gate`          |
| `Gate`               | `Code` (e.g. `"MSC-G03"`), `Name`, `Primitive` (string/enum: `Sequential`, `Conditional`, `NofN`, `Sla`), `ApproverCount` (int) | belongs to one `Stage`                                        |
| `Role`               | `Code` (e.g. `"POW-4"`), `Name`, `Family` (string)                                                                              | referenced by Gates **by Id value only** (see D-4 rule below) |

Sample MSC data you may use to seed/test (optional):

- Definition: `MSC`, "Maintaining Snags Class A Guide List", v1, active.
- Stage 1 "Collecting and Reviewing New Class A Snags" → Gate `MSC-G02` (Conditional, 1 approver).
- Stage 2 "Committee Meeting and Voting" → Gate `MSC-G03` (NofN, 5 approvers), Gate `MSC-G04` (NofN, 3 approvers).
- Stage 3 "Guide List Revision and Release" → Gate `MSC-G06` (Sla, 1 approver).
- Roles: `POW-4` (authority), `DCM` (authority), `CTL` (engineering).

---

## Required tech stack

- **.NET 10**, **C# 13**
- **EF Core 10**
- **SQL Server** (LocalDB is fine) — or **SQLite** if you prefer; state your choice in the README
- A `Ulid` library for identifiers (any reputable NuGet package). **Do not use `Guid` or `int` for primary keys.**

---

## Required tasks (these are graded)

### 1. Domain layer

Create a class library for the domain.

- Provide a base `Entity` class that **all four entities inherit from**. It must supply:
  - `public Ulid Id { get; init; }`
  - `public byte[] RowVersion { get; init; }` — for optimistic concurrency.
- Entities should use **private setters** and be created through a constructor or static factory method — no public mutable setters.
- A starter for the base class (you may use or improve this):

```csharp
public abstract class Entity
{
    public Ulid Id { get; init; } = Ulid.NewUlid();
    public byte[] RowVersion { get; init; } = [];
}
```

### 2. Infrastructure layer (DbContext-by-interface)

Create a separate class library for persistence.

- **Define an interface `IMscDbContext`** that exposes the `DbSet<>` properties and a `SaveChangesAsync` method. Repositories/consumers must depend on this interface, **not** on a concrete `DbContext`:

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

- **One `IEntityTypeConfiguration<T>` per entity** (four config classes). Each must:
  - Map `Id` as the key, stored as **`nvarchar(26)`** (a Ulid serializes to a 26-character string). Use a value converter (`Ulid` ⇄ `string`).
  - Map `RowVersion` as a concurrency token (`IsRowVersion()` on SQL Server, or `IsConcurrencyToken()` / `[Timestamp]` equivalent on SQLite — state how you handled it).
  - Set explicit `HasMaxLength`, `IsRequired`, and unique indexes where they make sense (e.g. `WorkflowDefinition.Code`, `Gate.Code`).

- **D-4 schema-isolation rule (must be enforced):**
  - Every entity maps to the **`msc`** schema: `builder.ToTable("WorkflowDefinitions", "msc")`, etc.
  - **No cross-schema navigation properties or foreign keys.** `Role` is treated as belonging to a _different bounded context_. A `Gate` (or `Stage`) that needs a role references it by **`Ulid` value** (e.g. `public Ulid ApproverRoleId { get; private set; }`) — **never** a `Role` navigation property or `HasOne<Role>()`.
  - Intra-schema relationships **are** allowed (e.g. `WorkflowDefinition → Stage → Gate` may use navigation properties, since they all live in `msc`).

### 3. Host layer (composition root)

Create a `DCS.Host` project (Web API or console — your choice).

- Implement a concrete `AppDbContext : DbContext, IMscDbContext`. It exposes each `DbSet<>` from the interface (`public DbSet<Gate> Gates => Set<Gate>();`).
- In `OnModelCreating`, apply all configurations via reflection:
  ```csharp
  modelBuilder.ApplyConfigurationsFromAssembly(typeof(SomeConfigInThatAssembly).Assembly);
  ```
  (Do **not** register the four configs by hand.)
- **DI wiring:** register `AppDbContext`, then **forward the interface to the same scoped instance**:
  ```csharp
  services.AddScoped<IMscDbContext>(sp => sp.GetRequiredService<AppDbContext>());
  ```
- The app must start, create the schema (via `EnsureCreated`, migrations, or a startup call — your choice), and successfully read/write at least one `WorkflowDefinition` with its Stages and Gates.

---

## Optional bonus (extra credit, not required)

Pick any that interest you — implement none, some, or all. State what you did in the README.

- **CQRS**: a command (`CreateWorkflowDefinition`) and a query (`GetWorkflowDefinitionByCode`) with a simple dispatcher.
- **Result pattern**: factory methods return a `Result<T>` (success/error) instead of throwing for expected failures.
- **Vertical slicing / feature folders** instead of layer-by-type folders.
- **Seeding**: seed the sample MSC data above on startup.
- **A minimal API endpoint**: `GET /workflows/{code}` returning the definition + stages + gates.
- **Unit tests**: e.g. a model-build test asserting every entity has the `msc` schema and a `RowVersion` concurrency token, and that no entity declares a `Role` navigation.
- **Concurrency test**: prove a stale `RowVersion` throws `DbUpdateConcurrencyException`.

---

## Deliverables

1. A Git repository (public or zipped) containing the solution.
2. A `README.md` with:
   - How to run it (`dotnet run`, connection string / provider choice, any setup).
   - Which optional items you attempted.
   - Anything you'd improve with more time.
3. The app must **build (`dotnet build`) and run (`dotnet run`)** out of the box.

---

## Evaluation rubric

| Area                         | Weight | What we look for                                                                                                                                      |
| ---------------------------- | -----: | ----------------------------------------------------------------------------------------------------------------------------------------------------- |
| **DbContext-by-interface**   |    25% | Consumers depend on `IMscDbContext`; concrete `AppDbContext` implements it; DI forwards interface → scoped concrete instance.                         |
| **Schema isolation (D-4)**   |    25% | Everything in `msc` schema; **zero** `Role` navigations / cross-schema FKs; cross-context references are `Ulid` values.                               |
| **Ulid + concurrency**       |    20% | `Ulid` PK stored as `nvarchar(26)`; `RowVersion` registered as concurrency token; no `Guid`/`int` keys.                                               |
| **EF configuration quality** |    15% | One `IEntityTypeConfiguration<T>` per entity; applied via `ApplyConfigurationsFromAssembly`; sensible `HasMaxLength` / `IsRequired` / unique indexes. |
| **Code quality & structure** |    15% | Clean layering, encapsulated entities (no public setters), readable, builds & runs cleanly.                                                           |

**Automatic deductions:** `Guid`/`int` primary keys; a `Role` navigation property or cross-schema FK; a second `DbContext`; configs registered by hand instead of by assembly scan.
