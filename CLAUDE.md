# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

It is the **single source of truth for AI coding agents** (Claude Code, Cursor, Copilot, Aider, etc.) working on this repository. Read it end-to-end before making changes.

> `AGENTS.md`, `.github/copilot-instructions.md` and `.cursor/rules/project.mdc` point here. Update this file — not the pointers.
>
> Companion: `docs/AGENT_GUIDE.md` explains how the assembled system behaves at runtime (SSO topology, trust boundaries, request flow through Gateway → Web.API / Auth.API). Read it before touching auth, Gateway, or BFF code. Rule precedence: this file > `AGENT_GUIDE.md` > inline comments.

---

## 1. Project identity

**BaseProjectScaffold** is a .NET 11 Clean Architecture / DDD starter template. It is meant to be **forked** for new backend services. Everything domain-specific is named `SampleEntity` — replace those placeholders when forking.

- Solution file: `BaseProjectScaffold.sln`
- Default branch: `main`
- Target framework: `net11.0`, set **once** in `Directory.Build.props` (projects don't repeat it). SDK pinned by `global.json` (11.0.100+). .NET 11 is STS (supported until Nov 2028); C# 15 is the default language version.
- Central Package Management: all versions live in `Directory.Packages.props`
- NuGet packages restore into a repo-local `.nuget-cache/` folder (configured in `nuget.config`, gitignored). This avoids permission issues with the global `~/.nuget/packages/` cache and keeps installs reproducible per checkout. Delete the folder to force a clean restore.
- Local orchestration: `src/AppHost` (Aspire 17, `aspire run`) runs every entrypoint plus the infra containers with the Aspire dashboard; `compose.yaml` stays the container path. The AppHost is dev tooling, not an entrypoint.
- Entrypoints: `Web.API` (HTTP/JSON), `Web.Blazor` (Blazor Server UI), `Worker` (RabbitMQ consumer), `CronJobs` (Cronos scheduler), `Auth.API` (standalone identity service — separate bounded context with its own DB), `Gateway` (YARP reverse proxy with Redis-backed introspection cache).

---

## 2. Architecture — the non-negotiables

Clean Architecture with strict dependency direction. These rules are **enforced by `tests/Web.API.IntegrationTests/Architecture/ArchitectureTests.cs`** — breaking them breaks the build.

```
Web.API    ──► Infra ──► Application ──► Domain ──► SharedKernel
Web.Blazor ──► Infra
CronJobs   ──► Infra
Worker     ──► Infra
Gateway    ──► Infra
Auth.API   ──► Auth.Infra ──► Auth.Application ──► Auth.Domain ──► SharedKernel   (also references Infra)
```

**Hard rules:**

| Rule | Why | Enforcement |
|---|---|---|
| `Domain` has **no** dependency on Application / Infra / EF Core | Keep domain pure | NetArchTest |
| `Application` has **no** dependency on Infra / ASP.NET Core | Testable in isolation | NetArchTest |
| `Infra` has **no** dependency on Web.API | Inversion of dependencies | NetArchTest |
| All `ICommandHandler<>` / `ICommandHandler<,>` / `IQueryHandler<,>` implementations must be `sealed` | Perf + clarity | NetArchTest |
| All `IEndpoint` implementations must be `sealed` | Same | NetArchTest |
| Endpoints inject the **handler interface**, never the concrete class | Otherwise the `ValidationDecorator` is bypassed | Manual (see §5) |
| Concrete `IMessagePublisher` implementations must live in `Infra` (not `Application`/`Worker`/`CronJobs`/`Web.API`/`Web.Blazor`) | Multiple entrypoints share a single broker abstraction | NetArchTest |
| Aggregates expose no `string`/`Guid`: typed ids + value objects; private ctor, no public setters (§12 "Rich domain") | Illegal states unrepresentable; the template is copied by every fork | `DomainModelTests` |
| OpenTelemetry wiring lives in `Infra.Observability` and is consumed by every entrypoint via `AddOpenTelemetryObservability(...)` | One source of truth for traces/metrics across services | Manual |

**If you need to break one of these rules, stop and justify it in a PR description — don't silently disable the test.**

---

## 3. Directory layout

```
src/
├── AppHost/                         # Aspire 17 AppHost (local dev only): containers + six services, same env vars as compose
├── SharedKernel/                    # Result, Error, ErrorType, ValidationError, Entity, Enumeration
├── Domain/                          # Aggregates + domain errors (placeholder: SampleEntities/)
├── Application/
│   ├── Abstractions/
│   │   ├── Authentication/          # IUserContext, IPasswordHasher, ITokenProvider, TokenInfo
│   │   ├── Behaviors/               # ValidationDecorator (Scrutor TryDecorate)
│   │   ├── Data/                    # IApplicationDbContext
│   │   └── Messaging/               # ICommand, IQuery, ICommandHandler, IQueryHandler, IMessagePublisher
│   ├── SampleEntities/              # <REPLACE> one folder per feature
│   │   ├── Create/                  # Command + Handler + Validator
│   │   ├── Dtos/                    # Response DTOs shared by the feature's use cases (one per file)
│   │   ├── GetById/                 # Query + Handler
│   │   ├── Publish/                 # Command/Validator/Handler that publishes via IMessagePublisher
│   │   └── Events/                  # Message contracts shared across publishers/consumers
│   └── DependencyInjection.cs       # AddApplication() — Scrutor scan + TryDecorate
├── Infra/
│   ├── Authentication/              # UserContext, PasswordHasher, TokenProvider, InvalidClaimException
│   ├── Config/                      # EF entity configurations (AbstractConfiguration<T>)
│   ├── Database/                    # ApplicationDbContext, Schemas
│   ├── Extensions/                  # ConfigurationExtensions (env-var → IConfiguration mapping)
│   ├── Messaging/                   # RabbitMqOptions, RabbitMqConnectionFactory, RabbitMqMessagePublisher
│   ├── Observability/               # OpenTelemetryExtensions (traces + metrics, OTLP exporter)
│   └── DependencyInjection.cs       # AddInfrastructure() + AddInfrastructureMessaging()
└── EntryPoints/
    ├── Web.API/                     # HTTP entrypoint — receives requests, can publish via IMessagePublisher
    │   ├── Endpoints/               # One folder per feature, each file implements IEndpoint;
    │   │                            # request bodies in Endpoints/<Feature>/Requests/
    │   ├── Extensions/              # EndpointExtensions, ResultExtensions, SecurityExtensions
    │   ├── OpenApi/                 # Built-in OpenAPI (AddOpenApi per API version) transformers;
    │   │                            # Swagger UI reads /openapi/v1.json in Development
    │   ├── Infrastructure/          # CustomResults (ProblemDetails mapping)
    │   ├── Middleware/              # GlobalExceptionHandlingMiddleware, RequestContextLoggingMiddleware,
    │   │                            # SecurityHeadersMiddleware
    │   ├── Program.cs               # Composition root
    │   ├── DependencyInjection.cs   # AddPresentation()
    │   ├── Dockerfile
    │   ├── appsettings.json         # ⚠️ empty secrets — env vars supply them
    │   └── appsettings.Development.json
    ├── Web.Blazor/                  # BFF (Blazor Server interactive) — cookie session, OIDC client of Auth.API,
    │   │                            # token store in Redis, calls Auth.API admin endpoints via the Gateway.
    │   │                            # No DbContext / EF Core / RabbitMQ dependency — Infra is referenced only
    │   │                            # for OpenTelemetry observability.
    │   ├── Authentication/          # BffAuthenticationExtensions (cookie + OIDC), TokenStore (RedisTokenStore)
    │   ├── Gateway/                 # IAdminGatewayClient (typed HttpClient hitting /api/auth/admin/*)
    │   ├── Components/              # Razor components: layout, PermissionView, admin pages (MudBlazor)
    │   ├── wwwroot/                 # Static assets
    │   ├── Program.cs               # Composition root: Redis + DataProtection + cookie+OIDC + IAdminGatewayClient
    │   ├── Dockerfile
    │   ├── appsettings.json
    │   └── appsettings.Development.json
    ├── CronJobs/                    # BackgroundService + Cronos scheduler — internal polling, publishes events
    │   ├── Jobs/                    # CronBackgroundService, SampleCronJob, SamplePollingJob (publish example)
    │   └── Dockerfile
    ├── Worker/                      # RabbitMQ consumer — extend with one consumer per queue/topic
    │   ├── Messaging/               # SampleMessageConsumer (uses Infra.Messaging primitives)
    │   └── Dockerfile
    ├── Gateway/                     # YARP reverse proxy with introspection cache
    │   ├── Authentication/          # IntrospectionCachingHandler, ForwardedIdentityTransform
    │   ├── HealthChecks/            # AuthApiHealthCheck
    │   ├── Program.cs
    │   ├── DependencyInjection.cs
    │   └── Dockerfile
    └── Auth.API/                    # Standalone identity service — separate bounded context
        ├── Authentication/          # OIDC + OpenIddict wiring
        ├── Endpoints/               # /connect/* endpoints (authorize, token, introspect, userinfo, logout)
        ├── Extensions/              # Service collection + endpoint extensions
        ├── Telemetry/               # ActivitySource + audit logging helpers
        ├── Program.cs               # Composition root (uses Auth.Infra + Auth.Application)
        ├── Dockerfile
        ├── appsettings.json         # ⚠️ empty secrets — env vars supply them
        └── appsettings.Development.json

# Auth bounded context (separate aggregate root + dedicated Postgres + Redis cache)
src/Auth.Domain/                     # Tenants, Users, Roles, Permissions aggregates
src/Auth.Application/                # Auth use cases (sign-in, JIT provisioning, introspection)
src/Auth.Infra/                      # AuthDbContext, OpenIddict EF stores, Redis cache, hosted seeders
                                     #   (OpenIddictClientSeedHostedService, PermissionSeedHostedService)

tests/
├── Domain.UnitTests/                # Pure domain tests
├── Application.UnitTests/
│   ├── Behaviors/                   # ValidationDecoratorTests
│   └── SampleEntities/              # Handler + Validator tests
├── Web.API.IntegrationTests/
│   ├── Architecture/                # NetArchTest + CodeOrganization (src/**) + DomainModelTests (Domain + Auth.Domain)
│   ├── Database/                    # ApplicationDbContextModelTests (schema-drift guard)
│   ├── Endpoints/                   # End-to-end via WebApplicationFactory
│   ├── Infrastructure/              # CustomWebApplicationFactory (EF InMemory + JWT)
│   └── Middleware/                  # GlobalExceptionHandlingMiddleware tests
├── Auth.Domain.UnitTests/           # Auth aggregate tests
├── Auth.Application.UnitTests/      # Auth handler/validator tests
├── Auth.API.IntegrationTests/       # WebApplicationFactory + Postgres/Redis Testcontainers + WireMock Entra
├── Gateway.IntegrationTests/        # YARP introspection cache + forwarded identity tests
├── Web.Blazor.IntegrationTests/     # BFF auth (cookie/OIDC, token store) + admin pages
└── Shared/AuthTestValues.cs         # Valid Auth value objects for test arrangement (linked, not a project)
```

---

## 4. Essential commands

```bash
# build / test
dotnet restore
dotnet build BaseProjectScaffold.sln
dotnet test BaseProjectScaffold.sln                                    # all 8 test projects
dotnet test tests/Application.UnitTests/Application.UnitTests.csproj   # unit only
dotnet test tests/Web.API.IntegrationTests                             # integration + architecture rules (no Docker)
dotnet test --filter "FullyQualifiedName~<TestName>"                   # single test
# Auth.API / Gateway / Web.Blazor integration tests use Testcontainers (Postgres/Redis) — Docker must be running.

# run
dotnet run --project src/EntryPoints/Web.API
dotnet run --project src/EntryPoints/Web.Blazor
dotnet run --project src/EntryPoints/CronJobs
dotnet run --project src/EntryPoints/Worker
dotnet run --project src/EntryPoints/Auth.API
dotnet run --project src/EntryPoints/Gateway

# local orchestration with Aspire (Aspire CLI 17: dotnet tool install -g Aspire.Cli)
aspire run                                      # from the repo root (aspire.config.json → src/AppHost); prints the dashboard URL
aspire run --isolated                           # random ports — use when 5002/5010/5100/5200 are taken (OIDC login then won't work)
aspire describe / aspire logs <resource> / aspire otel spans <resource> / aspire stop

# local infra
bash scripts/generate-dev-saml-cert.sh          # one-time: dev NetSuite SAML cert (compose mounts it into auth.api)
docker compose up -d                            # everything
docker compose up -d postgres auth-postgres rabbitmq redis seq   # infra only, run services from IDE

# EF Core migrations
dotnet ef migrations add <Name> \
  --project src/Infra --startup-project src/EntryPoints/Web.API \
  --output-dir Database/Migrations
dotnet ef database update \
  --project src/Infra --startup-project src/EntryPoints/Web.API
# ⚠️ Web.API does not reference Microsoft.EntityFrameworkCore.Design yet, so the two commands above
#    fail with "startup project doesn't reference ...Design". Auth.Infra has a design-time factory:
#    dotnet ef migrations add <Name> --project src/Auth.Infra --output-dir Database/Migrations
# To check a mapping change does NOT need a migration, run the model-drift tests instead:
dotnet test --filter "FullyQualifiedName~DbContextModelTests"

# format / lint (SonarAnalyzer runs during build)
dotnet format BaseProjectScaffold.sln
```

**Before claiming a task done:** `dotnet build` + `dotnet test` must pass cleanly.

---

## 5. How to add a new use case (canonical flow)

Replace `<Feature>` with the aggregate/feature name (e.g. `Orders`) and `<Action>` with the action (e.g. `Create`, `GetById`, `List`, `Update`).

**Start with the domain (§5.3).** The flow below assumes the aggregate, its typed id and its value objects already exist. `SampleEntity` is the reference implementation of every snippet here — copy its shape.

### 5.1 Command / write flow

1. **Command** — `src/Application/<Feature>/<Action>/<Action><Feature>Command.cs`:

   ```csharp
   using Application.Abstractions.Messaging;

   namespace Application.<Feature>.<Action>;

   public sealed record <Action><Feature>Command(string Name, string? Description)
       : ICommand<Guid>;   // or ICommand if no response payload
   ```

2. **Validator** — same folder, `<Action><Feature>CommandValidator.cs`:

   ```csharp
   using Domain.<Feature>;
   using FluentValidation;

   namespace Application.<Feature>.<Action>;

   internal sealed class <Action><Feature>CommandValidator
       : AbstractValidator<<Action><Feature>Command>
   {
       public <Action><Feature>CommandValidator()
       {
           // Mirror the value object's rule through its public constant — never restate the number.
           RuleFor(c => c.Name).NotEmpty().MaximumLength(<Feature>Name.MaxLength);
       }
   }
   ```

   Validator stays `internal` — `AddValidatorsFromAssembly(..., includeInternalTypes: true)` picks it up.

   The rule lives in **both** places on purpose: the validator produces an aggregated 400 with every failure; the value object guarantees the invariant even when a caller bypasses the validator (a job, a seeder, another entrypoint).

3. **Handler** — same folder, `<Action><Feature>CommandHandler.cs`:

   ```csharp
   using Application.Abstractions.Authentication;
   using Application.Abstractions.Data;
   using Application.Abstractions.Messaging;
   using Domain.<Feature>;
   using SharedKernel;

   namespace Application.<Feature>.<Action>;

   public sealed class <Action><Feature>CommandHandler(
       IApplicationDbContext dbContext,
       IUserContext userContext)
       : ICommandHandler<<Action><Feature>Command, Guid>
   {
       public async Task<Result<Guid>> Handle(
           <Action><Feature>Command command,
           CancellationToken cancellationToken)
       {
           Guid tenantId = userContext.TenantId
               ?? throw new InvalidOperationException("TenantId is required.");

           // The command carries primitives (boundary); the domain only accepts value objects.
           // A VO failure is returned as a Result — never thrown.
           Result<<Feature>Name> name = <Feature>Name.Create(command.Name);
           if (name.IsFailure)
           {
               return Result.Failure<Guid>(name.Error);
           }

           var entity = <Feature>.Create(TenantId.From(tenantId), name.Value, command.Description);

           dbContext.<Feature>s.Add(entity);
           await dbContext.SaveChangesAsync(cancellationToken);

           return entity.Id.Value;   // unwrap at the boundary: the response stays a bare Guid
       }
   }
   ```

   **Handler must be `public sealed`** (architecture test enforces sealed; public so the endpoint can inject the interface it exposes).

4. **Request body** — `src/EntryPoints/Web.API/Endpoints/<Feature>/Requests/<Action><Feature>Request.cs` (one record per file, never nested in the endpoint — see §12):

   ```csharp
   namespace Web.API.Endpoints.<Feature>.Requests;

   public sealed record <Action><Feature>Request(string Name, string? Description);
   ```

   **Endpoint** — `src/EntryPoints/Web.API/Endpoints/<Feature>/<Action><Feature>Endpoint.cs`:

   ```csharp
   using Application.Abstractions.Messaging;
   using Application.<Feature>.<Action>;
   using Web.API.Endpoints.<Feature>.Requests;
   using Web.API.Extensions;
   using Web.API.Infrastructure;

   namespace Web.API.Endpoints.<Feature>;

   internal sealed class <Action><Feature>Endpoint : IEndpoint
   {
       public void MapEndpoint(IEndpointRouteBuilder app)
       {
           app.MapPost("<feature>s", async (
                   <Action><Feature>Request request,
                   ICommandHandler<<Action><Feature>Command, Guid> handler,   // ← interface, not concrete class
                   CancellationToken cancellationToken) =>
               {
                   var command = new <Action><Feature>Command(request.Name, request.Description);
                   var result = await handler.Handle(command, cancellationToken);
                   return result.Match(
                       id => Results.Created($"/api/v1/<feature>s/{id}", new { id }),
                       CustomResults.Problem);
               })
               .WithTags(Tags.<Feature>)
               .WithName("<Action><Feature>")
               .RequireAuthorization();      // remove only with conscious justification
       }
   }
   ```

   **Critical:** inject `ICommandHandler<TCommand, TResponse>` — NOT the concrete handler class. The `ValidationDecorator` only intercepts the interface; injecting the concrete bypasses validation and is a silent bug.

5. **Tests**
   - `tests/Application.UnitTests/<Feature>/<Action><Feature>CommandValidatorTests.cs` — use `FluentValidation.TestHelper`
   - `tests/Application.UnitTests/<Feature>/<Action><Feature>CommandHandlerTests.cs` — mock `IApplicationDbContext` via Moq
   - `tests/Web.API.IntegrationTests/Endpoints/<Feature>EndpointTests.cs` — add `[Collection(WebApiCollection.Name)]` and take `CustomWebApplicationFactory` in the constructor

### 5.2 Query / read flow

Same pattern with `IQuery<TResponse>` + `IQueryHandler<TQuery, TResponse>`. **Queries are not validated by the decorator** (only commands). Use EF projection directly into a response DTO — never return domain entities.

The response DTO goes in `src/Application/<Feature>/Dtos/<Feature>Response.cs` (namespace `Application.<Feature>.Dtos`), **not** in the query file — the query file declares only the query. See §12.

```csharp
public async Task<Result<<Feature>Response>> Handle(
    Get<Feature>ByIdQuery query,
    CancellationToken cancellationToken)
{
    var id = <Feature>Id.From(query.Id);                     // wrap the boundary Guid once

    <Feature>Response? response = await dbContext.<Feature>s
        .Where(e => e.Id == id && !e.IsDeleted)              // compare typed values whole; always filter IsDeleted
        .Select(e => new <Feature>Response(e.Id.Value, e.Name.Value))   // `.Value` only in the final projection
        .FirstOrDefaultAsync(cancellationToken);

    return response is null
        ? Result.Failure<<Feature>Response>(<Feature>Errors.NotFound(id))
        : response;
}
```

LINQ rules for typed properties (they are EF `ValueConverter`s — opaque to the translator):

| Need | Write | Not |
|---|---|---|
| Equality filter | `e.Id == id`, `u.Email == email.Value` | `e.Id.Value == query.Id` |
| Text search / ordering | `((string)u.Email).Contains(s)`, `.OrderBy(u => (string)u.Email)` | `u.Email.Value.Contains(s)`, `.OrderBy(u => u.Email)` (InMemory cannot order a record) |
| `IN (...)` | `RoleId[] ids = [..]; ids.Contains(r.Id)` | a `Guid[]` against a typed column |
| Project a non-null VO/id | `.Select(e => new Dto(e.Id.Value, e.Name.Value))` | — |
| Project a **nullable** typed id | select it whole (`g.EntraGroupId`), unwrap after `ToListAsync` (`g.EntraGroupId?.Value`) | `g.EntraGroupId.Value.Value` inside `Select` (throws on InMemory) |

### 5.3 Domain entity + EF configuration

Reference implementation: `src/Domain/SampleEntities/`. Rules in §12 "Rich domain".

- `src/Domain/<Feature>/<Feature>Id.cs` — `readonly record struct <Feature>Id(Guid Value) : IStronglyTypedId<<Feature>Id, Guid>, IParsable<<Feature>Id>` with `New()` (`Guid.CreateVersion7()`) and `From(Guid)`. Copy `SampleEntityId` verbatim and rename.
- `src/Domain/<Feature>/<Feature>Name.cs` (one file per business concept with a rule) — `sealed record : IValueObject<string>`, **private** constructor, `public const int MaxLength`, `static Result<<Feature>Name> Create(string?)`, `explicit operator string`. Copy `SampleEntityName`.
- `src/Domain/<Feature>/<Feature>.cs` — inherits `Entity`; implements `ITenantOwned` if it has a `TenantId`. **Private** parameterless constructor, `{ get; private set; }` everywhere, a static factory (`Create`/`Register`/…) that calls `MarkCreated()`, and behaviour methods (`Rename`, `Deactivate`, …) instead of setters. Soft delete is `entity.MarkDeleted()`.
- `src/Domain/<Feature>/<Feature>Errors.cs` — static class: `NotFound(<Feature>Id id)`, plus one `Error.Validation` per VO rule (`<Feature>.NameRequired`, `<Feature>.NameTooLong`).
- `src/Infra/Config/<Feature>Configuration.cs` — inherits `AbstractConfiguration<<Feature>>`. **No `HasConversion`**: `MapValueObjects()` in the DbContext's `ConfigureConventions` registers a converter for every `IStronglyTypedId` / `IValueObject` by assembly scan. Use the VO constant for lengths: `HasMaxLength(<Feature>Name.MaxLength)`.
- `src/Infra/Database/ApplicationDbContext.cs` — add `DbSet<<Feature>> <Feature>s { get; set; }`
- `src/Application/Abstractions/Data/IApplicationDbContext.cs` — expose the same `DbSet`
- Create an EF migration (see §4). `ApplicationDbContextModelTests` / `AuthDbContextModelTests` go red until you do.

---

## 6. The Result / Error pattern

No exceptions for control flow. Handlers return `Result<T>` or `Result`. Error types in `SharedKernel.Error`:

| Factory | HTTP mapping via `CustomResults.Problem` |
|---|---|
| `Error.Validation(code, desc)` | 400 |
| `Error.NotFound(code, desc)` | 404 |
| `Error.Conflict(code, desc)` | 409 |
| `Error.Forbidden(code, desc)` | 403 |
| `Error.Problem(code, desc)` | 500 |
| `Error.Failure(code, desc)` | 500 |
| `ValidationError(Error[])` | 400 with `errors` extension |

`code` format: `<Feature>.<Rule>` (e.g. `SampleEntity.NotFound`). Define them as `public static readonly` fields or methods on `<Feature>Errors`.

Endpoints map `Result` to HTTP via `result.Match(onSuccess, CustomResults.Problem)` from `Web.API.Extensions.ResultExtensions`.

---

## 7. The validation pipeline

Registered in `Application/DependencyInjection.cs`:

```csharp
services.AddValidatorsFromAssembly(..., includeInternalTypes: true);
services.TryDecorate(typeof(ICommandHandler<,>), typeof(ValidationDecorator.CommandHandler<,>));
services.TryDecorate(typeof(ICommandHandler<>),  typeof(ValidationDecorator.CommandBaseHandler<>));
```

- **`TryDecorate`** (not `Decorate`) is intentional — it won't throw if no handlers of that shape exist.
- Validators run in parallel with `Task.WhenAll` then aggregate failures into a single `ValidationError`.
- Queries are **not** decorated — add input validation in the handler if needed, or introduce a query decorator.

---

## 8. Testing conventions

### Unit tests (`Application.UnitTests`, `Domain.UnitTests`)

- Use `Shouldly` for assertions (`result.IsSuccess.ShouldBeTrue()`).
- Use `Moq` for `IApplicationDbContext`; use EF InMemory (`Microsoft.EntityFrameworkCore.InMemory`) when you need actual `DbSet` query support. Use the **production** context over InMemory (`new ApplicationDbContext(inMemoryOptions)` — see `GetSampleEntityByIdQueryHandlerTests`; Auth uses `TestAuthDbContext`). A hand-rolled `DbContext` without `MapValueObjects()` makes EF treat value objects as entities ("No suitable constructor was found for the type 'XName'").
- Build domain objects through their factories, never object initializers. Auth tests get valid value objects from `AuthTestValues` (`tests/Shared/AuthTestValues.cs`, linked into every Auth test project): `User.PreProvision(TenantId.From(tenantId), AuthTestValues.Email("a@b.com"), AuthTestValues.DisplayName("A"))`.
- Assert on the primitive: `user.Email.Value.ShouldBe("a@b.com")`, `result.Value.ShouldBe(user.Id.Value)`. `FindAsync` takes the typed key: `ctx.Users.FindAsync(UserId.From(result.Value))`.
- Test class naming: `<SystemUnderTest>Tests`. Method naming: `Should_<ExpectedOutcome>_When<Condition>` or `<Method>_Should_<Outcome>`.
- AAA (Arrange-Act-Assert) with blank lines between sections.
- No test should touch the network, disk, or real database.

### Integration tests (`Web.API.IntegrationTests`)

- Put every test class in `[Collection(WebApiCollection.Name)]` — **one** `CustomWebApplicationFactory` for the whole assembly. Don't use `IClassFixture`: each factory starts its own WireMock and writes `Auth__*` into process-wide env vars, so parallel factories overwrite each other's Auth.API address and auth tests fail at random.
- Factory replaces real `DbContext` with EF InMemory, sets env vars (`DB_CONNECTION_STRING`, `Auth__*`) in its constructor **before** `Program.Main` runs, and starts a WireMock server impersonating Auth.API's `/connect/introspect`.
- Factory exposes `IssueTestToken(tenantId, subjectId, params permissions)` — returns an opaque token whose introspection response carries the requested claims (sub, tenant_id, permission). Pass that token via `Authorization: Bearer <token>` to test authenticated requests.
- When adding new EF-related tests, note the factory strips all `Microsoft.EntityFrameworkCore.*` descriptors to avoid the "multiple providers" error.
- **Always** test: 401 without token, happy path, the main validation failure path, the not-found path.

### Architecture tests

Assembly-level rules (dependencies, sealed) live in `ArchitectureTests.cs` (NetArchTest); the Auth equivalents live in `tests/Auth.API.IntegrationTests/Architecture/ArchitectureTests.cs`. Source-layout rules (DTO folders, one record per file, DTO-named types must be records — §12) live in `CodeOrganizationTests.cs`, which reads `src/**/*.cs` directly so it also covers `Auth.*`, `Web.Blazor` and `Gateway` without referencing them. Domain-shape rules (§12 "Rich domain") live in `DomainModelTests.cs` and cover `Domain` + `Auth.Domain`.

Schema drift is guarded by `ApplicationDbContextModelTests` (Web.API.IntegrationTests) and `AuthDbContextModelTests` (Auth.API.IntegrationTests): `HasPendingModelChanges()` against the latest migration snapshot, no database needed. Any mapping change that alters a column turns them red until a migration is added.

Add new rules to `ArchitectureTests.cs` whenever you introduce a new convention (e.g. "all validators end with `Validator`", "no `DateTime.Now` in Domain").

---

## 9. Security — hard rules

1. **Never** commit secrets. `appsettings.json` has empty strings for the `Auth` section and connection strings by design. Real values come from env vars:
   - **Web.API** (downstream of Gateway, validates opaque tokens via Auth.API introspection):
     - `Auth__Authority` — Auth.API base URL (e.g. `http://auth.api:8080`)
     - `Auth__IntrospectionEndpoint` — full URL of `/connect/introspect`
     - `Auth__IntrospectionClientId` (`web-api`) and `Auth__IntrospectionClientSecret` (`OPENIDDICT_WEB_API_SECRET`) — must match the seeded OpenIddict resource server with the `Endpoints.Introspection` permission
     - `Redis__ConnectionString` — when set, enables the shared `Infra.Authentication.IntrospectionCachingHandler` (token responses cached by SHA-256 hash with `IntrospectionCache:TtlSeconds` TTL, default 30s). Trust horizon: cache window means token revocation propagates within TTL — keep TTL ≤ 60s.
     - `DB_CONNECTION_STRING`
     - `RABBITMQ_HOST`, `RABBITMQ_USER`, `RABBITMQ_PASSWORD`
   - **`X-Forwarded-TenantId`** — set by the Gateway's `ForwardedIdentityTransform`. Web.API's `IUserContext.TenantId` reads the `tenant_id` claim first and falls back to this header. **Production must lock down inbound traffic so only the Gateway can set this header** (mTLS, network policy, or IP allowlist) — otherwise an external client can spoof tenant identity by sending the header directly.
   - **Auth.API**:
     - `AUTH_DB_CONNECTION_STRING` (or `ConnectionStrings__AuthDb`) — dedicated Postgres for the auth bounded context
     - `Redis__ConnectionString` (or `REDIS_CONNECTION_STRING`)
     - `ENTRA_TENANT_ID`, `ENTRA_CLIENT_ID`, `ENTRA_CLIENT_SECRET`, `ENTRA_AUTHORITY` — Microsoft Entra ID (OIDC) federation
     - `OPENIDDICT_BFF_SECRET`, `OPENIDDICT_WEB_API_SECRET`, `OPENIDDICT_GATEWAY_SECRET` — client secrets seeded into OpenIddict applications. **In production these MUST fail-fast at startup if missing or using a default value.**
   - **Gateway**:
     - `Auth__Authority` — Auth.API base URL used for OIDC discovery
     - `Auth__IntrospectionEndpoint` — full URL of `/connect/introspect` (defaults to `{Authority}/connect/introspect`)
     - `Auth__IntrospectionClientId` (defaults to `gateway`) and `Auth__IntrospectionClientSecret` (`OPENIDDICT_GATEWAY_SECRET`) — must match a seeded OpenIddict resource server with the `Endpoints.Introspection` permission
     - `Redis__ConnectionString` — Redis used by `IntrospectionCachingHandler`
     - `IntrospectionCache__TtlSeconds` (defaults to `30`) — TTL for cached introspection responses
     - `ReverseProxy__*` — YARP routes/clusters (see `compose.yaml` for the full env-var-driven config)
   - **Web.Blazor (BFF)** — does NOT need `JWT_SECRET`, `DB_CONNECTION_STRING`, or any RabbitMQ vars. It is an OIDC client only, so it only needs:
     - `Auth__Authority` — Auth.API base URL (e.g. `http://auth.api:8080`)
     - `Auth__ClientId` — must be `bff-blazor` (matches the seeded OpenIddict client)
     - `Auth__ClientSecret` (`OPENIDDICT_BFF_SECRET`) — client secret for code+PKCE+secret
     - `Redis__ConnectionString` — backs the server-side token store, the DataProtection key ring, and the distributed cache
     - `Gateway__BaseUrl` — used by `IAdminGatewayClient` to reach Auth.API admin endpoints (e.g. `http://gateway:8080`)
   - **NetSuite SAML outbound SSO** (Plan 4 — Auth.API only):
     - `NetSuite__AccountId` — your NetSuite account number (e.g. `1234567`)
     - `NetSuite__SamlAcsUrl` — `https://system.netsuite.com/saml2/acs?account={AccountId}`
     - `NetSuite__SamlAudience` — typically `https://system.netsuite.com/sp/{AccountId}` (verify under NetSuite SAML SP setup)
     - `NetSuite__SamlIssuer` — your IdP entityId (e.g. `https://auth.example.com/saml/netsuite`)
     - `NetSuite__SamlSigningCertificatePath` — path to a PFX file holding the RSA-SHA256 signing key
     - `NetSuite__SamlSigningCertificatePassword` — PFX password
     - **Local dev**: run `bash scripts/generate-dev-saml-cert.sh` once to generate `src/EntryPoints/Auth.API/dev-certs/netsuite-saml.pfx` (gitignored). The compose file mounts that folder at `/app/dev-certs:ro`.
     - **Production**: provision the cert via your secret store and upload the matching X.509 public certificate to NetSuite under `Setup → Integration → SAML Single Sign-on`.
2. **Every endpoint** gets `.RequireAuthorization()` by default. If an endpoint must be public, call `.AllowAnonymous()` and explain why in the PR.
3. **No raw SQL with string concatenation.** EF Core parameterises automatically; use `FromSqlInterpolated` if you need raw SQL.
4. **Never return domain entities from endpoints.** Always project into a DTO / response record.
5. **Never log PII, passwords, or tokens.** Serilog is structured — scrub sensitive fields explicitly.
6. **GlobalExceptionHandlingMiddleware** must never leak `exception.Message` for unknown exceptions — the generic message is intentional.
7. **CORS**: add origins to `Cors:AllowedOrigins` in config, never use `AllowAnyOrigin()` in code.
8. **Rate limiter**: default is 100 req/min per identity; tune `SecurityExtensions.AddApiRateLimiting` if a specific endpoint needs different limits.
9. **Password hashing**: use the provided `IPasswordHasher` (PBKDF2); never roll your own.

---

## 10. Logging (Serilog)

- Configured in `appsettings.json` under `Serilog`. Sinks: Console + Seq.
- **Always** use structured logging: `logger.LogInformation("User {UserId} did {Action}", userId, action)` — never string interpolation.
- Request context enrichment is wired via `RequestContextLoggingMiddleware` — correlation IDs, user IDs appear automatically.
- For domain events, log at `Information`. Unhandled exceptions are logged at `Error` by `GlobalExceptionHandlingMiddleware`.

---

## 11. Background services

### Messaging (`src/Infra/Messaging`)

Cross-cutting RabbitMQ infrastructure lives here so all four entrypoints share it:

- `RabbitMqOptions` — bound from `RabbitMq:*` config (defaults to `sample.exchange` topic).
- `RabbitMqConnectionFactory` — singleton, lazy-init, caches the `IConnection` for the process.
- `RabbitMqMessagePublisher : IMessagePublisher` — opens an ephemeral channel per publish, declares the exchange (idempotent), serializes payload as persistent JSON.
- Wire it in any entrypoint via `services.AddInfrastructureMessaging(configuration)`. The method validates that `Host` / `User` / `Password` / `ExchangeName` are present — startup fails fast otherwise.
- Consumers (`BackgroundService`-derived classes) live in `src/EntryPoints/Worker/Messaging/`. They resolve `RabbitMqConnectionFactory` from DI and create their own channel for `BasicConsumeAsync`.

### CronJobs (`src/EntryPoints/CronJobs`)

- Inherit `CronBackgroundService` in `Jobs/CronBackgroundService.cs` and override `DoWorkAsync`.
- Register in `Program.cs` with `builder.Services.AddHostedService<YourJob>()`.
- Schedule comes from `CronJobs:<JobName>` config section parsed by Cronos.

### Worker (`src/EntryPoints/Worker`)

- Inherit `BackgroundService`. Example: `Messaging/SampleMessageConsumer.cs`.
- Use the async RabbitMQ.Client 7.x API (`IChannel`, `BasicConsumeAsync`, `AsyncEventingBasicConsumer`).
- Connection config lives in `RabbitMqOptions` bound from `RabbitMq:*` config.

### Auth.API (`src/EntryPoints/Auth.API`)

- Standalone identity service — does **not** share `ApplicationDbContext` with the rest of the scaffold. Owns its own Postgres database (`auth_db`) via `AuthDbContext` in `src/Auth.Infra`, plus a Redis cache for session/token lookups.
- Federates Microsoft Entra ID (OIDC) for human users and issues opaque reference tokens validated through `/connect/introspect`.
- Two hosted services run at startup and seed required state idempotently:
  - `OpenIddictClientSeedHostedService` — seeds the BFF, Web.API, and Gateway OpenIddict applications using the `OPENIDDICT_*_SECRET` env vars.
  - `PermissionSeedHostedService` — seeds default roles + permissions into `auth_db`.
- Architecture rules also cover `Auth.Domain` / `Auth.Application` / `Auth.Infra` — see `tests/Web.API.IntegrationTests/Architecture/ArchitectureTests.cs`.

### Web.Blazor (`src/EntryPoints/Web.Blazor`)

- Blazor Server with Interactive Server render mode (`AddInteractiveServerComponents` + `AddInteractiveServerRenderMode`).
- It is a **BFF**, not a direct consumer of the Application layer: it references only `Infra` (for OpenTelemetry), has no DbContext / handlers, and does not call `AddInfrastructure`. Data comes from Auth.API admin endpoints through the Gateway via `IAdminGatewayClient`.
- Auth is cookie session + OIDC (code + PKCE) against Auth.API (`BffAuthenticationExtensions`); access/refresh tokens live server-side in Redis (`RedisTokenStore`), never in the browser.
- Tests: `tests/Web.Blazor.IntegrationTests`.

---

### AppHost (`src/AppHost`, Aspire 17)

- Local dev orchestration only. `aspire run` from the repo root (`aspire.config.json` → `src/AppHost/AppHost.csproj`). Requires the Aspire CLI 17 and Docker.
- **Services are wired through the same env vars as `compose.yaml`** (§9): `DB_CONNECTION_STRING`, `ConnectionStrings__AuthDb`, `Redis__ConnectionString`, `RABBITMQ_*`, `Auth__*`, `ReverseProxy__Clusters__*`, `Serilog__WriteTo__1__Args__ServerUrl`. No entrypoint references Aspire packages or knows it runs under Aspire — keep it that way. When you add an env var to a service, add it to **both** `compose.yaml` and `AppHost.cs`.
- Connection strings go in as `resource.Resource.ConnectionStringExpression`; composed values (`{authUrl}/connect/introspect`) as `ReferenceExpression.Create($"...")`. Never pass a `ParameterResource`/`EndpointReferenceExpression` through the `object` overload of `WithEnvironment`.
- HTTP services keep **fixed** host ports (Web.API 5010, Web.Blazor 5002, Auth.API 5100, Gateway 5200) because the BFF redirect URI and the OpenIddict issuer are seeded with them. Infra containers use dynamic ports.
- No ServiceDefaults project: OpenTelemetry stays in `Infra.Observability`; the dashboard receives it because Aspire injects `OTEL_EXPORTER_OTLP_ENDPOINT`.
- Dev secrets are AppHost parameters (`openiddict-*-secret`) with compose's dev defaults; override with `dotnet user-secrets set Parameters:<name> <value> --project src/AppHost`. Generated infra passwords live in the AppHost's user secrets.
- Worker / CronJobs register `AddDatabase` (not `AddInfrastructure`): they have no HTTP pipeline, so they must not require `Auth:*`.

## 11.bis Observability — OpenTelemetry

`src/Infra/Observability/OpenTelemetryExtensions.cs` exposes a single composition entrypoint:

```csharp
services.AddOpenTelemetryObservability(
    configuration,
    serviceName: "Web.API",          // becomes service.name resource attribute
    includeAspNetCore: true);        // false for Worker / CronJobs (no HTTP server)
```

What's wired:

- **Tracing**: `AddSource(serviceName)`, EF Core (`Microsoft.EntityFrameworkCore` ActivitySource), Npgsql (`Npgsql.OpenTelemetry`), `HttpClient`. `AspNetCore` instrumentation only when `includeAspNetCore: true`.
- **Metrics**: process / runtime / `HttpClient`. `AspNetCore` metrics only when `includeAspNetCore: true`.
- **Exporter**: OTLP, enabled when `OpenTelemetry:OtlpEndpoint` (or env var `OTEL_EXPORTER_OTLP_ENDPOINT`) is set. No exporter ⇒ providers register but emit nowhere — useful for dev.

Add a service-specific `ActivitySource`:

```csharp
private static readonly ActivitySource Source = new("Web.API");
using Activity? activity = Source.StartActivity("CreateSampleEntity");
```

Custom sources need to be registered with `tracing.AddSource("YourSource")` — extend `OpenTelemetryExtensions` if the source is shared across services.

Local dev: point an OpenTelemetry collector at `http://localhost:4317` and set `OTEL_EXPORTER_OTLP_ENDPOINT=http://localhost:4317`. Or run Jaeger / Aspire dashboard / Seq with the OTLP receiver.

---

## 12. Style & conventions

- `ImplicitUsings` + `Nullable` are enabled solution-wide.
- `file-scoped namespaces` everywhere.
- Records for DTOs / commands / queries / responses (`public sealed record`).
- **DTOs and records live in dedicated folders, one record per file, file name = record name.** Never declare a DTO next to the command/query that returns it, and never nest a record inside a class (endpoints included). Where each kind goes:

  | Kind | Folder | Namespace |
  |---|---|---|
  | Command / Query | `<Feature>/<Action>/` (only the command/query in the file; file ends in `Command.cs` / `Query.cs`) | `<Layer>.<Feature>.<Action>` |
  | Response / Summary / Ref / any other DTO in `Application` / `Auth.Application` | `<Feature>/Dtos/` — shared by every use case of the feature (e.g. `Admin/Users/Dtos/UserDetailResponse.cs`) | `<Layer>.<Feature>.Dtos` |
  | DTO shared across features | `Common/Dtos/` (e.g. `PagedResponse<T>`) | `<Layer>.Common.Dtos` |
  | Message contracts (RabbitMQ) | `<Feature>/Events/` | `<Layer>.<Feature>.Events` |
  | HTTP request body (Web.API / Auth.API) | `Endpoints/<Feature>/Requests/<Action><Feature>Request.cs` | `<Api>.Endpoints.<Feature>.Requests` |
  | Web.Blazor typed-client contracts | `Gateway/Contracts/` | `Web.Blazor.Gateway.Contracts` |
  | Other entrypoint-internal records | `<Area>/Dtos/` | `<Api>.<Area>.Dtos` |

  `Domain`, `Auth.Domain` and `SharedKernel` are exempt — records there are value objects / building blocks (`Error`), not DTOs. Enforced by `tests/Web.API.IntegrationTests/Architecture/CodeOrganizationTests.cs`, which scans every `.cs` file under `src/`.

  A type named like a DTO (`*Response`, `*Request`, `*Dto`, `*Summary`, `*Ref`) **must be a `record`** — a `class`/`struct` with that suffix fails `DtoNamedTypes_Should_BeRecords`, because it would otherwise escape every rule above. Options classes (`*Options`) are not DTOs and stay mutable classes.

### Rich domain — no primitive obsession

Every concept with identity or a business rule gets its own type in the domain. `string` / `Guid` on an aggregate is a bug unless it is on the allowlist. Enforced by `tests/Web.API.IntegrationTests/Architecture/DomainModelTests.cs` (covers `Domain` + `Auth.Domain`).

**Two shapes, nothing else:**

| | Strongly-typed id | Business value object |
|---|---|---|
| Use for | identity: `UserId`, `RoleId`, `TenantId`, external ids like `EntraObjectId` | a concept with a rule: `Email`, `RoleName`, `RedirectUri`, `PermissionCode` |
| Shape | `readonly record struct XId(Guid Value) : IStronglyTypedId<XId, Guid>, IParsable<XId>` | `sealed record X : IValueObject<string>` with a **private** ctor |
| Construction | `XId.New()` (`Guid.CreateVersion7()`), `XId.From(guid)` — no validation, ids are opaque | `static Result<X> Create(string?)` — never throws; `public const int MaxLength` for validators and EF |
| Extras | `IParsable` makes `MapGet("x/{id}", (XId id) => …)` bind | `explicit operator string` for LINQ text search |
| EF mapping | automatic `ValueConverter` via `MapValueObjects()` — same column, no migration | same; rehydrated through the private ctor (reads skip `Create`, so tightening a rule never makes old rows unreadable) |
| Where | `<Feature>/` next to the aggregate; shared across features → `Auth.Domain/Common/`; shared across bounded contexts → `SharedKernel` (`TenantId`) | same |

**Rules:**

- **No `ValueObject` base class.** `record` already gives structural equality.
- Aggregates: private parameterless ctor, no public setters, static factory, behaviour methods. Tenant-scoped aggregates implement `ITenantOwned` (the tenant guard in `AuthDbContext` depends on it — never go back to a `"TenantId"` string lookup).
- **The boundary keeps primitives.** Commands, queries, request bodies and response DTOs carry `Guid` / `string`; the HTTP contract never changes shape. Handlers wrap on the way in (`RoleId.From(command.Id)`, `RoleName.Create(command.Name)`) and unwrap on the way out (`role.Id.Value`).
- Application abstractions that talk about domain concepts take the domain types: `ITenantContext.TenantId` is a `TenantId`, `IPermissionResolver` takes `TenantId`/`UserId` and returns `PermissionCode`s, `IClientSecretHasher` returns a `ClientSecretHash`.
- **Not everything becomes a VO.** A wrapper must buy an invariant. Free text whose only rule is a max length (`Description`) and forensic data that must never be rejected (audit `Ip`/`UserAgent`/`Detail`) stay primitive — and go on `DomainModelTests.PrimitiveAllowlist` with the reason. A stale allowlist entry also fails the build.
- If composing several `Result<VO>` in one handler gets verbose in many handlers, add a `Result.Combine` helper then — not before (§15).
- `SharedKernel.Json.StronglyTypedIdJsonConverterFactory` serializes typed ids as bare GUIDs. It is not registered anywhere yet because no DTO carries a typed id; register it in the entrypoint's JSON options the day one does.
- Classes for handlers (`public sealed class`).
- `internal` for validators, endpoints, and EF configurations (the `InternalsVisibleTo` attribute exposes them to tests).
- Primary constructors are preferred (`public sealed class Foo(IDep dep) : IBar`).
- No `I`-prefix exceptions: interfaces always start with `I`.
- `async` methods take `CancellationToken` as the **last** parameter and pass it to every awaited call.
- SonarAnalyzer runs on build — respect its warnings unless you have reason to suppress.

---

## 13. Common pitfalls (read before fighting the compiler)

| Symptom | Cause | Fix |
|---|---|---|
| Endpoint returns 400 without hitting handler | Expected — validator failed | Check `result.Error` is `ValidationError` |
| Endpoint skips validation entirely | Injected concrete handler class | Inject `ICommandHandler<,>` interface instead |
| `Scrutor.DecorationException: Could not find any registered services` | Used `Decorate` where no services match | Use `TryDecorate` |
| Integration test throws "Multiple database providers registered" | `AddDbContext` called twice without cleanup | Strip all `Microsoft.EntityFrameworkCore.*` descriptors in factory (already done in `CustomWebApplicationFactory`) |
| `Auth:Authority is required` on startup | `Auth__*` env vars missing | Set `Auth__Authority`, `Auth__IntrospectionEndpoint`, `Auth__IntrospectionClientId`, `Auth__IntrospectionClientSecret` (see §9). |
| Web.API returns 401 for every request | Introspection responses say `active=false` | Verify the seeded `web-api` client secret in Auth.API matches `OPENIDDICT_WEB_API_SECRET`, and that Auth.API and Web.API share the same issuer URL. |
| Web.API returns 403 instead of 200 with a valid token | Token is missing the required `permission` claim | Issue the token with the right permission (`sample.read`, `sample.write`, etc.); permissions live in `PermissionCodes.All`. |
| Moq `Can not create proxy for type ... not accessible` | Private/nested test types | Make them `public` or skip Moq (use a hand-rolled stub) |
| Handler is not registered | Returning `internal sealed class` handler | Make it `public sealed class` (Scrutor scans, but DI resolves via the interface) |
| `CS1061: 'Result<T>' does not contain 'Match'` | Missing `using Web.API.Extensions;` | Add the import |
| OpenIddict reference token returns `active=false` on introspection | Token expired or resource server client not seeded | Check token TTL and that the resource server client (`web-api`/`gateway`) is correctly seeded by `OpenIddictClientSeedHostedService` |
| Entra `tid` claim missing on principal | Authority misconfigured or strict issuer validation | Verify `Entra:Authority` and that `ValidateIssuer = false` (we accept multi-tenant tokens and validate via our `Tenants` table) |
| Auth.API fails to start with `OpenIddict has not been registered as a default identifier generator` | Migration not applied | Apply migrations — the `InitialAuthSchema` migration includes the OpenIddict EF tables |
| TestServer cannot reach Entra over HTTPS | OIDC discovery requires HTTPS by default | Set `OpenIdConnectOptions.RequireHttpsMetadata = false` in dev/test only |
| Gateway returns 401 for valid token | Introspection client not seeded or wrong secret | Check `Auth:IntrospectionClientId/Secret` match a seeded resource server with `Endpoints.Introspection` permission |
| Token revoked but Gateway still admits requests | Introspection cache hit (default TTL 30s) | Reduce `IntrospectionCache:TtlSeconds`, or call `/connect/revocation` and wait up to TTL |
| Downstream service can't read identity | Forward headers missing | Look for `X-Forwarded-User` / `X-Forwarded-TenantId` headers (set by `ForwardedIdentityTransform`; Plan 5 reads them in Web.API) |
| Web.Blazor BFF returns 500 on first OIDC callback | OIDC handler refusing the discovery doc over HTTP | Make sure `RequireHttpsMetadata = false` in `BffAuthenticationExtensions` for Dev — Auth.API runs on plain HTTP locally; production must flip this back to `true` |
| `session_id` claim missing on the principal | `OnTokenValidated` did not fire because another `Configure<OpenIdConnectOptions>` overrode the events delegate | The `services.AddOptions<OpenIdConnectOptions>(scheme).Configure<ITokenStore>(...)` call must run **before** any other configure-options call on the same scheme, otherwise the later `Configure` replaces `Events.OnTokenValidated` |
| MudDataGrid loads infinitely on an admin page | Server pagination contract broken | The grid's `ServerData` callback must return a `GridData<T>` whose `TotalItems` matches the upstream `total`. Check `IAdminGatewayClient` actually returns `PagedResponse<T>.Total` — a `0` total leaves MudDataGrid spinning forever |
| NetSuite SAML POST rejected (`InvalidIssuer` / `InvalidAudience`) | `NetSuite__SamlIssuer` / `NetSuite__SamlAudience` mismatch with the SP-side configuration in NetSuite | The IdP entityId you set in NetSuite's SAML SP setup must match `NetSuite__SamlIssuer` byte-for-byte; the `Audience` in the assertion must match what NetSuite expects (typically `https://system.netsuite.com/sp/{AccountId}`) |
| NetSuite SAML POST rejected with `Signature validation failed` | The X.509 public cert uploaded to NetSuite does not match the signing PFX | Re-export the public cert from `netsuite-saml.pfx` (or use `netsuite-saml.crt` from the dev-cert script) and re-upload to NetSuite |
| NetSuite SAML POST rejected with `NotOnOrAfter` / clock skew | Server clock drift > 5 min vs. NetSuite | Tighten NTP on the Auth.API host; the `subjectConfirmationLifetime` is intentionally short (5 min) per `NetSuiteSamlSigner` |
| NetSuite returns "User not found" after a successful POST | The signed `NameID` (= `User.NetSuiteEmail`) does not match an active NetSuite user's email | Update the user's NetSuite email in the BFF admin UI (`/admin/users/{id}` → "Set NetSuite email") |
| `NetSuite SAML is not configured` thrown at runtime | One of `NetSuite__AccountId / SamlAcsUrl / SamlAudience / SamlIssuer / SamlSigningCertificatePath` is empty | Configure all five — `NetSuiteSamlOptions.IsConfigured` checks the set as a whole |
| Gateway / Web.API calls `/connect/introspect` on every request even with Redis configured | The introspection cache handler is not attached to OpenIddict's HttpClient. OpenIddict doesn't expose a `DelegatingHandler` API and its IHttpClientFactory client name is internal (6.x used the bare assembly name; 7.x changed it) | Always wire the cache through `AddIntrospectionResponseCache(...)` — it registers `IntrospectionCacheHandlerFilter`, which matches the `OpenIddict.Validation.SystemNetHttp` name **prefix**. Never `PostConfigure<HttpClientFactoryOptions>` an exact client name. `Gateway.IntegrationTests` `CacheBehaviorTests` guards this |
| Auth.API tests (or local token issuance) hang forever on macOS at the first successful `/connect/token` | `AddDevelopmentSigningCertificate()` / `AddDevelopmentEncryptionCertificate()` read the macOS Keychain; after the `dotnet` host binary changes (new SDK) the Keychain waits on an access prompt | Tests set `OpenIddict__UseEphemeralKeys=true` (in-memory keys). Locally, approve the Keychain prompt once, or set the same flag |
| `No suitable constructor was found for the type 'XName'` (EF) | A `DbContext` without `MapValueObjects()` in `ConfigureConventions` (typically a hand-rolled test context) maps the value object as an entity | Use the production context over InMemory, or add `configurationBuilder.MapValueObjects(...)` |
| `The LINQ expression ... could not be translated` on a VO / typed id | `.Value` used inside `Where`/`OrderBy` — the converter makes the property opaque | Compare whole (`u.Email == email`) or cast (`((string)u.Email).Contains(s)`); `.Value` only in the final `Select` |
| `Nullable object must have a value` from a list query | A nullable typed id unwrapped inside `Select` (`g.EntraGroupId.Value.Value`) | Select it whole, unwrap after `ToListAsync` (`g.EntraGroupId?.Value`) |
| InMemory throws when ordering by a VO | `OrderBy(u => u.Email)` compares records, which aren't `IComparable` | `OrderBy(u => (string)u.Email)` |
| `The key value ... was of type 'Guid', which does not match the property type of 'UserId'` | `FindAsync(guid)` on a typed key | `FindAsync(UserId.From(guid))` |
| `TenantId.From(...)` does not compile inside a test class | The class has a field/property named `TenantId` that shadows the type | Rename the field (`TestTenantId`) |
| ComplexProperty looks tempting for VOs | EF InMemory does not support complex types at all (save, materialize or query) — ~16 test files would break | VOs use `ValueConverter` (decided in the rich-domain spike, see `docs/superpowers/specs/2026-09-02-rich-domain-value-objects-design.md`) |
| `"/path"` accepted as an absolute URI | On Unix `Uri.TryCreate("/path", UriKind.Absolute, …)` succeeds as `file:///path` | Check the scheme too (`RedirectUri` requires http/https) |
| `*DbContextModelTests` red after a refactor | The EF model no longer matches the latest migration snapshot | If the column change is intended, add a migration; if not (e.g. a VO converter renamed a column), fix the mapping |
| `aspire run`: `address already in use` on 5002/5010/5100/5200 | A Compose stack or a `dotnet run` of the same service is already listening | Stop it, or `aspire run --isolated` (random ports; OIDC login through the BFF won't work there) |
| `CS0234: 'Embedded' does not exist in namespace 'Microsoft.Extensions.Validation'` in `Web.Blazor.GlobalUsings.g.cs` | An editor build host (e.g. VS Code C# Dev Kit) running an older SDK (.NET 10) writes into the same `obj/` and its Razor targets add that global using | Point the editor at the .NET 11 SDK (install it system-wide and restart the editor), then rebuild. Not a code problem |

---

## 14. Forking checklist (when using this scaffold for a new project)

1. Replace `BaseProjectScaffold` with your project name in:
   - `BaseProjectScaffold.sln`
   - `CronJobs.csproj` and `Web.Blazor.csproj` `<UserSecretsId>` and `<AssemblyName>`
   - `README.md`
   - Drop entrypoints you don't need (e.g. delete `Web.Blazor` if API-only) and remove their `compose.yaml` services + Dockerfile path references.
2. Replace `SampleEntity` / `SampleEntities` with your first real aggregate:
   - `src/Domain/SampleEntities/` → `src/Domain/<YourEntity>/`
   - `src/Application/SampleEntities/` → `src/Application/<YourEntity>/`
   - `src/Infra/Config/SampleEntityConfiguration.cs`
   - Endpoints under `src/EntryPoints/Web.API/Endpoints/SampleEntity/`
   - Tests in all three test projects
   - `IApplicationDbContext.SampleEntities` and `ApplicationDbContext.SampleEntities`
3. Update the OpenIddict client ids / secrets seeded by `OpenIddictClientSeedHostedService` (`bff-blazor`, `web-api`, `gateway`) and the matching `Auth__*` env vars.
4. Update `compose.yaml` service names, DB name, ports.
5. Generate a fresh initial migration.
6. Rewrite `README.md` for the new project (keep the shape: EN + PT + Mermaid flow).
7. Update this `CLAUDE.md` — remove scaffold-specific notes, keep rules that still apply.

---

## 15. When in doubt

- Prefer **deleting** placeholder code over adapting it — the scaffold is a skeleton, not a library.
- If a rule in this file conflicts with the user's explicit request, **ask before bending it**.
- If you discover a convention that isn't written here, **add it to §12 or §13** in the same PR.
- Don't invent abstractions ahead of real need. Three similar handlers is fine; add a base class only when the fourth shows up and the repetition hurts.
