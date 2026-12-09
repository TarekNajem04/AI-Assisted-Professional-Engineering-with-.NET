# Architecture Patterns Toolkit — Chapter 04 Sample

This sample is the runnable companion to **Chapter 04 — Modern .NET Architecture Fundamentals**. It demonstrates the chapter's central claim: architectural boundaries are engineering contracts enforced by project references, interface ports, composition-root registration, and architectural tests — not folder conventions.

The sample is a small order-placement service built with four source projects, three test projects, and a feature module for the Orders slice. The default runtime profile is deterministic and self-contained; SQL Server is an opt-in adapter.

## What it demonstrates

| Chapter section | Sample implementation |
|---|---|
| S02 — layered architecture, interface contracts, composition root, lifetimes | `Domain`, `Application`, `Infrastructure`, `Api` projects; `IOrderRepository`, `IInventoryService`, `IUnitOfWork`, `IEventPublisher`; `Program.cs` composition root; scoped unit of work |
| S03 — dependency rule and framework-free domain | Domain has no framework references; NetArchTest rules reject Domain → Application/Infrastructure/EF Core and Application → Infrastructure/ASP.NET Core |
| S04 — feature slices and module ownership | `Application/Features/Orders` and `Api/Features/Orders`; `OrdersModule` owns its registrations and endpoint mappings |
| S05 — DI at scale and container validation | `ValidateOnBuild` and `ValidateScopes` at startup; registration split by layer and module; a composition test resolves the real use cases |
| S06 — gray-zone boundary decisions | `docs/adr/0001-boundary-decisions.md` records DTO ownership, shared-kernel policy, inventory anti-corruption adapter, and domain-event payload decisions |

S01 (runtime evolution) is discussed in the chapter but is not a runtime feature of this sample. The README states that explicitly rather than implying coverage.

## Project structure

```
ArchitecturePatternsToolkit.slnx
src/
  ArchitecturePatternsToolkit.Domain/          entities, value objects, ports, domain events
  ArchitecturePatternsToolkit.Application/     use cases, request/response contracts, application ports
  ArchitecturePatternsToolkit.Infrastructure/  in-memory adapters, optional EF Core adapter, DI module
  ArchitecturePatternsToolkit.Api/             composition root, Orders feature module, error mapping
tests/
  ArchitecturePatternsToolkit.ArchTests/       dependency-rule and framework-boundary tests
  ArchitecturePatternsToolkit.UnitTests/       domain, value-object, use-case, validation, compensation tests
  ArchitecturePatternsToolkit.IntegrationTests/ real host HTTP tests, EF round-trip, DI composition tests
```

Dependency direction:

```
Api ──► Infrastructure ──► Application ──► Domain
 │                              │
 └──────────────────────────────┴──────────► Domain
```

`Domain` depends on nothing. `Application` depends only on `Domain`. `Infrastructure` implements ports from `Application` and `Domain`. `Api` is the only composition root.

## Prerequisites

- .NET 9 SDK (the sample targets `net9.0`).
- No SQL Server instance is required for the default profile.
- For the optional SQL Server profile: a reachable SQL Server and permission to create a database.

## Build, test, and format

From this directory:

```powershell
dotnet restore ArchitecturePatternsToolkit.slnx
dotnet build ArchitecturePatternsToolkit.slnx --no-restore -warnaserror
dotnet test ArchitecturePatternsToolkit.slnx --no-build
dotnet format ArchitecturePatternsToolkit.slnx --verify-no-changes --no-restore
```

Expected result: build succeeds with **0 warnings and 0 errors**, all tests pass, and the format check exits `0`.

## Run the default in-memory profile

```powershell
dotnet run --project src/ArchitecturePatternsToolkit.Api --urls http://127.0.0.1:5094
```

The host validates the service graph at startup. Orders are stored in a process-wide in-memory store, so the data is intentionally lost when the process stops.

## Run the optional SQL Server profile

The sample selects persistence through configuration. The default is `InMemory`.

```powershell
$env:Persistence__Provider = 'SqlServer'
$env:ConnectionStrings__DefaultConnection = 'Server=localhost;Database=ArchitecturePatternsToolkit;Trusted_Connection=True;TrustServerCertificate=True'
dotnet run --project src/ArchitecturePatternsToolkit.Api --urls http://127.0.0.1:5094
```

For this sample, the SqlServer profile calls `EnsureCreated` at startup so the schema exists on first run. `EnsureCreated` is not a production migration strategy; replace it with migrations before using the adapter outside the sample.

If `Persistence:Provider` is `SqlServer` and no connection string is configured, startup fails fast with a clear message instead of deferring the failure to the first request.

## Endpoints

| Method | Path | Purpose |
|---|---|---|
| GET | `/` | Sample metadata and endpoint list |
| GET | `/health` | Liveness probe |
| POST | `/orders` | Validates input, reserves inventory, places and persists an order |
| GET | `/orders/{id:guid}` | Returns the order status, total, currency, item count, and creation time |

Example requests:

```powershell
Invoke-RestMethod http://127.0.0.1:5094/health
# Healthy

$body = @{
    customerId = [guid]::NewGuid()
    items = @(@{ productId = [guid]::NewGuid(); quantity = 2; unitPrice = 25.00; currency = 'USD' })
} | ConvertTo-Json -Depth 5

$created = Invoke-RestMethod http://127.0.0.1:5094/orders -Method Post -ContentType 'application/json' -Body $body
$created
# orderId
# --------
# d0cae3b8-cee7-4cbc-aa18-d020b015df55

Invoke-RestMethod "http://127.0.0.1:5094/orders/$($created.orderId)"
# orderId      : d0cae3b8-cee7-4cbc-aa18-d020b015df55
# status       : Submitted
# totalAmount  : 50.0
# currency     : USD
# itemCount    : 1
# createdAt    : 12/09/2026 18:29:34
```

Error behavior:

| Case | Response |
|---|---|
| Empty item list, empty customer/product id, non-positive quantity, negative price, missing currency | `400` ProblemDetails with `title: "Validation failed"` |
| Requested quantity exceeds available stock | `409` ProblemDetails with `title: "Inventory conflict"` |
| Unknown order id | `404` |
| Unexpected failure | `500` ProblemDetails; the exception is logged and the response does not leak internals |

## What is simulated

- **Inventory** — `InMemoryInventoryService` gives unknown products a configurable stock level (`Inventory:DefaultStock`, default `100`) and is thread-safe. It is an adapter behind the Domain-owned `IInventoryService` port, not a domain rule.
- **Events** — `InMemoryEventPublisher` stores published domain events in a thread-safe queue. There is no broker, outbox, or delivery guarantee.
- **Persistence** — the default `InMemoryOrderRepository`/`InMemoryUnitOfWork` pair stages orders in a scoped session and commits them to a process-wide store. The optional `EfCoreOrderRepository` maps order lines and the `Money` value object and is verified with an EF Core in-memory round-trip test.
- **Identity and authorization** — the sample accepts a caller-supplied `customerId`; there is no authentication or authorization.

## Known limitations

- Single process, no distributed transaction, no outbox, no retry policy, and no telemetry.
- In-memory data is lost on restart; the default profile is for deterministic demonstration, not production persistence.
- `EnsureCreated` is sample-only; the SqlServer adapter would need migrations for real deployment.
- The sample does not implement S01 runtime-evolution mechanisms.
- No API versioning or OpenAPI document is shipped, to keep the dependency surface small.

## Verification transcript

Environment: Windows, PowerShell 7.7.0, .NET SDK 11.0.101 building `net9.0`, .NET 9.0.23 runtime.

```text
$ dotnet restore ArchitecturePatternsToolkit.slnx --verbosity minimal
restore exit: 0

$ dotnet build ArchitecturePatternsToolkit.slnx --no-restore -warnaserror --verbosity minimal
Build succeeded.
    0 Warning(s)
    0 Error(s)
build exit: 0

$ dotnet test ArchitecturePatternsToolkit.slnx --no-build --verbosity minimal
Passed!  - Failed: 0, Passed: 28, Skipped: 0, Total: 28 - ArchitecturePatternsToolkit.UnitTests.dll (net9.0)
Passed!  - Failed: 0, Passed: 10, Skipped: 0, Total: 10 - ArchitecturePatternsToolkit.ArchTests.dll (net9.0)
Passed!  - Failed: 0, Passed: 10, Skipped: 0, Total: 10 - ArchitecturePatternsToolkit.IntegrationTests.dll (net9.0)
test exit: 0

$ dotnet format ArchitecturePatternsToolkit.slnx --verify-no-changes --no-restore --verbosity minimal
verify exit: 0

$ dotnet run --project src/ArchitecturePatternsToolkit.Api --no-build --urls http://127.0.0.1:5093
GET  /health              -> 200 Healthy
GET  /                    -> 200 {"name":"ArchitecturePatternsToolkit","chapter":"04","persistence":"InMemory (default)",...}
POST /orders (valid)      -> 201 {"orderId":"d0cae3b8-cee7-4cbc-aa18-d020b015df55"}
GET  /orders/{id}         -> 200 {"status":"Submitted","totalAmount":50.0,"currency":"USD","itemCount":1,...}
GET  /orders/{unknown}    -> 404
POST /orders (empty)      -> 400 ProblemDetails {"title":"Validation failed","status":400,...}
POST /orders (out-stock)  -> 409 ProblemDetails {"title":"Inventory conflict","status":409,...}
```

No unhandled request failed with an empty body. The two `An unhandled exception has occurred while executing the request.` lines in the development log are produced by ASP.NET Core's exception-handler middleware before the registered `GlobalExceptionHandler` writes the ProblemDetails response; the responses themselves are the structured `400`/`409` bodies shown above.

**VERDICT: PASS**

## Chapter mapping

- Layering, ports, composition root, lifetimes — `Program.cs`, `InfrastructureServiceExtensions.cs`, `OrdersModule.cs`.
- Dependency rule and architectural tests — `DependencyRulesTests.cs`.
- Feature slices and module ownership — `Application/Features/Orders`, `Api/Features/Orders`.
- DI validation — `Program.cs` (`ValidateOnBuild`, `ValidateScopes`), `ServiceRegistrationTests.cs`.
- Gray-zone records — `docs/adr/0001-boundary-decisions.md`.
- Domain behavior — `Order`, `Money`, `OrderTests`, `MoneyTests`.
- Use-case behavior — `PlaceOrderUseCase`, `PlaceOrderUseCaseTests`, `PlaceOrderValidationTests`.
- HTTP and persistence contracts — `ApiEndpointTests`, `EfCorePersistenceTests`.
