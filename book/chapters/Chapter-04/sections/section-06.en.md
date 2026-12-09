# Section 06 — Architectural Boundaries: Where Rules Hold and Where They Bend

## The Gray Zone Is Where Architecture Actually Lives

Every previous section in this chapter argued for boundaries: layered architecture divides systems horizontally, Clean Architecture and hexagonal architecture invert dependencies to shield business logic, separation of concerns isolates responsibilities, and dependency injection composes those isolated pieces at runtime. The argument has been consistent — boundaries are engineering contracts enforced by the compiler, not suggestions documented in wiki pages.

But every engineer who has applied these patterns in production encounters a category of decisions that the patterns do not resolve cleanly. Where does a static helper method belong — in the Domain project because it operates on domain types, or in a Shared kernel because multiple layers use it? Where does a cross-cutting concern like structured logging or distributed tracing sit — in the Infrastructure layer because it touches external systems, or in the Application layer because every use case needs it? What about a DTO that both the API layer and the Application layer consume — does it belong in the Application project (where the use case defines it) or in a shared contract package (where both consumers need it)?

These questions define the **gray zone**: the region where architectural rules apply ambiguously, where the compiler cannot enforce a clear decision, and where teams most often introduce the slow structural drift that eventually produces a big ball of mud. The gray zone is not a failure of the architectural patterns. It is an inherent property of any boundary system that tries to divide a continuous reality into discrete regions. The engineering response is not to eliminate the gray zone — that is impossible — but to develop clear decision frameworks for navigating it and to codify those decisions so they are not re-litigated on every new pull request.

The cost of an unmanaged gray zone compounds differently from the cost of a broken rule. A broken dependency rule is caught by architectural tests, fixed, and forgotten. An unresolved gray-zone decision is not caught by any test — each developer resolves it by habit, and those habits diverge across the team. After six months, one developer's utility method lives in the Application project, another's in a Shared folder, and a third's as a private static method duplicated in three places. None of these choices violates a written rule. All of them violate the unstated convention the team believes it is following. This is why architecture decision records (ADRs) matter more in the gray zone than anywhere else: the decision record converts an implicit, drifting consensus into an explicit, reviewable contract that the next developer can consult instead of reinventing.

## The Framework

```mermaid id="diagram-04-07"
%%{init: {'theme': 'dark', 'themeVariables': { 'primaryColor': '#0a1628', 'primaryTextColor': '#e0e0e0', 'primaryBorderColor': '#1e3a5f', 'lineColor': '#2563eb', 'secondaryColor': '#1e3a5f', 'tertiaryColor': '#0f766e', 'fontSize': '14px' }}}%%
flowchart TB
    subgraph INSIDE ["Inside the Boundary"]
        direction TB
        I1["Domain Entities<br/>Order, Customer, Product"]
        I2["Domain Interfaces<br/>IOrderRepository, IEventPublisher"]
        I3["Use Cases<br/>PlaceOrderUseCase"]
        I4["Business Rules<br/>Pricing, Validation, State"]
    end

    subgraph VIOLATION ["Boundary Violations"]
        direction TB
        V1["Domain → EF Core DbContext"]
        V2["Use Case → ILogger<Controller>"]
        V3["Entity → JsonSerializer.Serialize()"]
        V4["Use Case → IHttpClientFactory"]
    end

    subgraph GRAY ["Gray Zone — Requires Decision"]
        direction TB
        G1["Static Helper Methods<br/>Money.FromCents()"]
        G2["Cross-Cutting Concerns<br/>Logging, Metrics, Tracing"]
        G3["Shared DTOs<br/>PlaceOrderRequest across layers"]
        G4["Extension Methods<br/>string.ToSnakeCase()"]
        G5["Domain Events<br/>OrderPlacedEvent payload"]
        G6["Validation Attributes<br/>[Required], [Range] on DTOs"]
    end

    INSIDE -.->|"clear contract"| I1
    GRAY -.->|"ambiguous — needs ADR"| G1
    VIOLATION -.->|"must be caught by tests"| V1

    style INSIDE fill:#0d2818,stroke:#22c55e,color:#e0e0e0
    style VIOLATION fill:#3d0000,stroke:#ef4444,color:#fca5a5
    style GRAY fill:#1a1500,stroke:#f59e0b,color:#fef3c7
```

The diagram classifies every element in a .NET solution into one of three zones. The green zone contains elements with unambiguous placement: domain entities belong in the Domain project, use cases belong in the Application project, and infrastructure adapters belong in the Infrastructure project. The compiler and architectural tests enforce these placements. The red zone contains violations — dependencies that cross boundaries in the wrong direction, such as a Domain entity referencing an EF Core type. These are caught by NetArchTest rules and must be treated as build failures. The amber zone is the gray zone: elements whose correct placement depends on context, team conventions, and explicit decisions that go beyond what any architectural pattern prescribes. This section is about navigating the amber zone.

## C# Code: Two Approaches

### Approach A — Ambiguous Boundaries (The Gradual Drift)

```csharp id="code-04-09"
// Target Framework: .NET 9.0
// Chapter: 04 | Section: 06
// Approach A: OrderService with logging, caching, persistence, and event
// publishing — all responsibilities mixed into one class with no clear
// boundary contracts. Cross-cutting concerns bleed into business logic.

using System.Text.Json;
using Microsoft.Extensions.Logging;

// --- Where does this class belong? It references ILogger (Infrastructure),
// IDistributedCache (Infrastructure), AppDbContext (Infrastructure),
// and IEventPublisher (Application). It sits in no clear layer. ---

public class OrderService
{
    private readonly AppDbContext _dbContext;
    private readonly IDistributedCache _cache;
    private readonly ILogger<OrderService> _logger;
    private readonly IEventPublisher _eventPublisher;

    public OrderService(
        AppDbContext dbContext,
        IDistributedCache cache,
        ILogger<OrderService> logger,
        IEventPublisher eventPublisher)
    {
        _dbContext = dbContext;
        _cache = cache;
        _logger = logger;
        _eventPublisher = eventPublisher;
    }

    public async Task<Order?> GetOrderAsync(int orderId)
    {
        // Logging: cross-cutting concern embedded in business logic
        _logger.LogInformation("Fetching order {OrderId}", orderId);

        // Caching: infrastructure concern embedded in business logic
        var cacheKey = $"order:{orderId}";
        var cached = await _cache.GetStringAsync(cacheKey);
        if (cached is not null)
        {
            _logger.LogInformation("Cache hit for order {OrderId}", orderId);
            return JsonSerializer.Deserialize<Order>(cached);
        }

        // Persistence: direct EF Core dependency
        var order = await _dbContext.Orders
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == orderId);

        if (order is not null)
        {
            // Serialization: infrastructure concern mixed with domain
            await _cache.SetStringAsync(cacheKey, JsonSerializer.Serialize(order));
        }

        return order;
    }

    public async Task<Order> PlaceOrderAsync(PlaceOrderRequest request)
    {
        _logger.LogInformation("Placing order for customer {CustomerId}",
            request.CustomerId);

        // Business rule: validation embedded alongside infrastructure
        if (request.Items.Count == 0)
            throw new InvalidOperationException("Order must have at least one item");

        // Business rule: pricing logic tangled with persistence
        var total = request.Items.Sum(i => i.UnitPrice * i.Quantity);
        if (total > 10_000m)
        {
            _logger.LogWarning("Large order total: {Total}", total);
        }

        // Business rule: state transitions mixed with EF Core tracking
        var order = new Order
        {
            CustomerId = request.CustomerId,
            Items = request.Items.Select(i => new OrderItem
            {
                ProductId = i.ProductId,
                Quantity = i.Quantity,
                UnitPrice = i.UnitPrice
            }).ToList(),
            TotalAmount = total,
            Status = OrderStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };

        _dbContext.Orders.Add(order);
        await _dbContext.SaveChangesAsync();

        // Event publishing: another cross-cutting concern in business logic
        var @event = new OrderPlacedEvent(order.Id, order.CustomerId, total);
        await _eventPublisher.PublishAsync(@event);

        // Cache invalidation: infrastructure concern in business logic
        await _cache.RemoveAsync("orders:list");

        _logger.LogInformation("Order {OrderId} placed successfully", order.Id);
        return order;
    }
}

// --- DTO: Where does PlaceOrderRequest belong? It is used by the API
// controller AND the use case. Currently it lives here, inside the same
// file as the business logic — no layer boundary. ---

public record PlaceOrderRequest(
    int CustomerId,
    List<OrderItemDto> Items);

public record OrderItemDto(
    int ProductId,
    int Quantity,
    decimal UnitPrice);
```

**What goes wrong in Approach A:**

1. **No boundary contracts.** `OrderService` depends directly on concrete types: `AppDbContext`, `IDistributedCache`, `ILogger<OrderService>`. Each dependency is a different architectural layer (persistence, caching, observability), yet all are wired into a single class with no interface boundary separating them.
2. **Cross-cutting concerns infect business logic.** Logging, caching, and event publishing are woven into every method. Changing the caching strategy requires modifying business logic. Changing the log level requires recompiling the domain service. These are separate concerns that happen to share the same execution path.
3. **DTO placement is ambiguous.** `PlaceOrderRequest` is consumed by the API layer (the controller that receives the HTTP body) and the Application layer (the use case that processes it). Without an explicit decision about where DTOs live, they accumulate in whatever file someone last edited, drifting toward the implementation rather than toward the contract.
4. **Testing requires all dependencies.** To unit test `PlaceOrderAsync`, you need a real or mocked `AppDbContext`, a real or mocked `IDistributedCache`, a real or mocked `ILogger`, and a real or mocked `IEventPublisher`. The test surface is the full infrastructure stack, not just the business rule being tested.
5. **The service is unreplaceable.** Swapping EF Core for an HTTP API requires modifying `OrderService` directly. Swapping Redis for an in-memory cache requires modifying the same class. Every infrastructure change touches the business logic.

### Approach B — Clear Boundaries With Explicit Contracts

```csharp id="code-04-10"
// Target Framework: .NET 9.0
// Chapter: 04 | Section: 06
// Approach B: OrderService depends only on domain and application
// interfaces. Each cross-cutting concern is behind an interface, owned
// by a separate layer, and independently replaceable.

// --- Domain Layer: interfaces that the application core defines ---
// These interfaces live in ArchitecturePatternsToolkit.Domain or
// ArchitecturePatternsToolkit.Application — NOT in Infrastructure.

public interface IPersistenceService
{
    Task<Order?> GetByIdAsync(int orderId);
    Task SaveAsync(Order order);
    Task InvalidateListCacheAsync();
}

public interface ICacheService
{
    Task<T?> GetAsync<T>(string key);
    Task SetAsync<T>(string key, T value, TimeSpan? expiry = null);
    Task RemoveAsync(string key);
}

public interface IEventPublisher
{
    Task PublishAsync<TEvent>(TEvent domainEvent);
}

public interface IOrderLoggingService
{
    void LogOrderFetch(int orderId);
    void LogOrderPlaced(int orderId, int customerId, decimal total);
    void LogLargeOrder(decimal total);
    void LogCacheHit(int orderId);
}

// --- Application Layer: PlaceOrderRequest DTO lives here, owned by the
// use case that defines the contract. Both the API layer and the
// Application layer reference this type through a shared project. ---

public record PlaceOrderRequest(
    int CustomerId,
    List<OrderItemDto> Items);

public record OrderItemDto(
    int ProductId,
    int Quantity,
    decimal UnitPrice);

// --- Application Layer: use case depends ONLY on interfaces ---
// No concrete types from Infrastructure. No logging framework. No cache
// library. No ORM. Pure business logic expressed through contracts.

public class PlaceOrderUseCase
{
    private readonly IPersistenceService _persistence;
    private readonly ICacheService _cache;
    private readonly IEventPublisher _events;
    private readonly IOrderLoggingService _logging;

    public PlaceOrderUseCase(
        IPersistenceService persistence,
        ICacheService cache,
        IEventPublisher events,
        IOrderLoggingService logging)
    {
        _persistence = persistence;
        _cache = cache;
        _events = events;
        _logging = logging;
    }

    public async Task<Order> ExecuteAsync(PlaceOrderRequest request)
    {
        if (request.Items.Count == 0)
            throw new InvalidOperationException("Order must have at least one item");

        var total = request.Items.Sum(i => i.UnitPrice * i.Quantity);
        if (total > 10_000m)
            _logging.LogLargeOrder(total);

        var order = new Order
        {
            CustomerId = request.CustomerId,
            Items = request.Items.Select(i => new OrderItem
            {
                ProductId = i.ProductId,
                Quantity = i.Quantity,
                UnitPrice = i.UnitPrice
            }).ToList(),
            TotalAmount = total,
            Status = OrderStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };

        await _persistence.SaveAsync(order);
        await _events.PublishAsync(new OrderPlacedEvent(
            order.Id, order.CustomerId, total));
        await _cache.RemoveAsync("orders:list");

        _logging.LogOrderPlaced(order.Id, order.CustomerId, total);
        return order;
    }
}

// --- Infrastructure Layer: concrete implementations ---
// Each adapter lives in Infrastructure, implements one interface, and
// handles one concern. Changing Redis to in-memory cache requires
// replacing only CacheService — no business logic touches.

public class EfPersistenceService : IPersistenceService
{
    private readonly AppDbContext _dbContext;

    public EfPersistenceService(AppDbContext dbContext)
        => _dbContext = dbContext;

    public async Task<Order?> GetByIdAsync(int orderId)
        => await _dbContext.Orders
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == orderId);

    public async Task SaveAsync(Order order)
    {
        _dbContext.Orders.Add(order);
        await _dbContext.SaveChangesAsync();
    }

    public async Task InvalidateListCacheAsync()
        => await Task.CompletedTask;
}

public class RedisCacheService : ICacheService
{
    private readonly IDistributedCache _cache;

    public RedisCacheService(IDistributedCache cache)
        => _cache = cache;

    public async Task<T?> GetAsync<T>(string key)
    {
        var raw = await _cache.GetStringAsync(key);
        return raw is null ? default : JsonSerializer.Deserialize<T>(raw);
    }

    public async Task SetAsync<T>(string key, T value, TimeSpan? expiry = null)
        => await _cache.SetStringAsync(key, JsonSerializer.Serialize(value));

    public async Task RemoveAsync(string key)
        => await _cache.RemoveAsync(key);
}

public class StructuredLoggingService : IOrderLoggingService
{
    private readonly ILogger<StructuredLoggingService> _logger;

    public StructuredLoggingService(ILogger<StructuredLoggingService> logger)
        => _logger = logger;

    public void LogOrderFetch(int orderId)
        => _logger.LogInformation("Fetching order {OrderId}", orderId);

    public void LogOrderPlaced(int orderId, int customerId, decimal total)
        => _logger.LogInformation(
            "Order {OrderId} placed for customer {CustomerId}, total {Total}",
            orderId, customerId, total);

    public void LogLargeOrder(decimal total)
        => _logger.LogWarning("Large order total: {Total}", total);

    public void LogCacheHit(int orderId)
        => _logger.LogInformation("Cache hit for order {OrderId}", orderId);
}
```

**What Approach B achieves:**

1. **Every dependency has a clear owner.** `IPersistenceService` is implemented by Infrastructure and consumed by Application. The interface is the boundary contract — it lives in the Application layer, and the concrete implementation lives in Infrastructure. The dependency arrow points inward.
2. **Cross-cutting concerns are isolated behind interfaces.** Logging, caching, and event publishing are separate classes implementing separate interfaces. Swapping the logging framework, replacing Redis with an in-memory cache, or changing the event transport requires modifying one adapter class, not the business logic.
3. **DTO ownership is explicit.** `PlaceOrderRequest` lives in the Application project. The API layer references the Application project to access the DTO. Both layers share the same type through a compile-time project reference, not through duplication or a shared package whose ownership is unclear.
4. **Testing targets business logic directly.** Unit tests for `PlaceOrderUseCase` inject mock implementations of four focused interfaces. No EF Core DbContext. No Redis connection. No logging framework. The test surface is the business rule, not the infrastructure stack.
5. **Infrastructure is replaceable.** Replacing EF Core with an HTTP API means writing a new `IPersistenceService` implementation and changing one DI registration. The use case does not recompile.

## Operational Implications

### Gray Zone Traps

The most common gray zone trap is **implicit shared state** — a static class like `CurrentUser` or `DateTimeProvider` that multiple layers access without an explicit dependency. These static helpers bypass the DI container entirely, making them invisible to the architectural boundary system. The compiler does not catch them because static access produces no project reference. Architectural tests do not catch them because the framework checks dependency direction, not static coupling. The only defense is convention: static helpers that access cross-cutting state must be wrapped behind interfaces and registered through DI, even when the shortcut seems harmless.

A second trap is **extension methods on framework types**. An extension method like `string.ToSnakeCase()` or `IQueryable<T>.Paginate()` appears to belong to the type it extends rather than to any architectural layer. In practice, extension methods accumulate in a Shared or Common project that every layer references, creating an invisible dependency hub. The boundary violation is subtle: every layer depends on the Shared project, but no layer depends on any other layer through it — the hub exists outside the dependency graph that architectural tests verify. The fix is to scope extension methods to the layer that uses them, or to accept the Shared project as an explicit, documented exception to the dependency rules.

### When Rules Should Bend vs. When They Must Hold

Architectural boundaries are engineering tools, not religious laws. A rule that prevents structural decay should hold absolutely: Domain must never reference Infrastructure, use cases must never reference concrete implementations, and entities must never serialize themselves. These rules are enforced by project references and architectural tests because violation introduces coupling that compounds over time.

Rules should bend for **cross-cutting concerns that genuinely operate across all layers**. Structured logging, distributed tracing, and correlation-ID propagation are infrastructure that every layer needs. Forcing each layer to define its own logging interface and register its own adapter produces duplication without safety. The pragmatic decision is to define a single logging abstraction in a shared contract, accept that this contract is a documented exception to the dependency graph, and verify the exception through code review rather than architectural tests.

The test for whether a rule should bend: **if bending the rule introduces a coupling that will compound under future changes, the rule must hold. If bending the rule introduces a single, stable, well-documented exception that does not grow over time, the bend is acceptable.**

### Team Alignment and Documentation as Boundary Enforcement

In teams larger than three engineers, architectural boundaries degrade not because the rules are wrong but because the rules are not consistently understood. One developer treats a DTO as belonging to the API layer; another treats it as belonging to the Application layer. Both are reasonable. Both produce different dependency graphs. Both are correct within their own mental model. The result is a codebase where the same concept has different placements depending on who last edited it.

The engineering solution is **Architectural Decision Records (ADRs)**. An ADR is a short document that records one architectural decision, the context that produced it, the alternatives considered, and the consequences of the choice. ADRs do not replace code or tests — they replace the unwritten assumptions that cause inconsistency across developers.

For the gray zone, an ADR answers questions like: "Where do shared DTOs live?" The answer is recorded once — for example, "DTOs consumed by multiple layers live in the Application project, referenced by the API project through a direct project reference" — and every subsequent developer follows the recorded decision without re-litigating it.

### Testing as Boundary Enforcement

Architectural tests enforce dependency direction. Tests for the gray zone enforce **placement conventions** that the compiler cannot verify. A test can assert that no DTO class appears in the Domain project. A test can verify that no static helper method accesses `IHttpContextAccessor` directly. A test can confirm that every cross-cutting concern is registered through DI and not accessed through static calls.

These tests operate at a different level from NetArchTest dependency rules. They verify conventions that the team has agreed upon, encoded in an ADR, and automated as a regression gate. The test is not checking a compiler-enforced rule — it is checking a team-enforced rule. The distinction matters: compiler-enforced rules cannot be bypassed without a build failure; team-enforced rules can be bypassed but the test catches the bypass immediately, before code review, before merge, before production.

### Shared DTOs Across Boundaries

The placement of DTOs is one of the most frequently debated gray zone decisions. The options:

- **DTOs in the Application project.** The use case defines the contract. The API layer references the Application project to access the DTO. This is the Clean Architecture prescription: the inner layer defines the interface, the outer layer consumes it.
- **DTOs in a shared contract package.** Both the Application and API layers reference a `Contracts` project containing shared DTOs. This avoids coupling the API layer to the Application project but introduces a third project whose ownership and versioning must be managed.
- **DTOs in the API project.** The API layer defines the contract, and the Application layer references the API project. This inverts the dependency arrow, which violates Clean Architecture and should be treated as a boundary violation, not a gray zone.

The recommended approach for most .NET systems: DTOs live in the Application project. The API layer references the Application project. This maintains the inward-pointing dependency arrow and gives the use case ownership over its own contract. The gray zone is resolved by choosing the option that preserves the most important structural invariant — dependency direction — over the option that minimizes project references.

### Domain Events as Boundary Signals

Domain events are a gray zone element with a clear placement rule once the pattern is understood. The event *definition* — the class that declares the event and its payload — belongs in the Domain project. It is a domain concept: something happened in the business that other parts of the system may care about. The event *publisher* interface belongs in the Application project: the use case decides when to publish. The event *handler* implementation belongs in the Infrastructure project: the adapter that publishes the event to a message broker, an in-memory queue, or a webhook.

This three-layer split — definition, interface, implementation — is the same dependency inversion pattern that governs repositories and services. The domain defines what happened. The application decides when to notify. The infrastructure decides how to deliver. The event crosses boundaries not as a violation but as a deliberate, interface-mediated signal between layers.

## Comparison Table

| Dimension | Clear Boundary | Ambiguous Boundary | Gray Zone |
|---|---|---|---|
| **Signal** | Dependency points inward; interface owned by inner layer | Concrete types cross layers; no interface boundary | Element is used by multiple layers with no clear owner |
| **Enforcing Principle** | Project references + NetArchTest tests | None — relies on developer awareness only | Team conventions + ADRs + placement tests |
| **Common Violation** | Domain references Infrastructure | Use case depends on concrete EF Core type | Static helpers accessed without DI; DTOs duplicated across layers |
| **Risk of Getting Wrong** | Low — compiler catches violations | High — coupling compounds silently | Medium — inconsistency across developers; different developers make different choices for the same concept |
| **Where It Shows Up** | Build failure (immediate, clear) | Production maintenance cost (delayed, diffuse) | Code review disagreements (intermittent, human-dependent) |
| **Remedy** | Fix the project reference | Extract interface, register via DI | Record decision in ADR, automate placement test |

The table distinguishes three categories of boundary behavior. Clear boundaries produce build failures that developers fix immediately. Ambiguous boundaries produce coupling that accumulates until refactoring becomes a project-level effort. Gray zone elements produce inconsistency that manifests as code review friction, divergent implementations of the same concept, and onboarding confusion for new team members. Each category requires a different enforcement strategy: compiler for clear boundaries, interface extraction for ambiguous boundaries, and documented decisions plus automated placement tests for gray zone elements.

## Chapter Close: From Architecture to Domain

This chapter established the architectural skeleton of a .NET system: layered architecture for horizontal decomposition, Clean and Hexagonal Architecture for dependency inversion, separation of concerns for responsibility assignment, DI for runtime composition, and enforced boundaries with pragmatic gray-zone navigation. The six sections form a progressive argument: from the historical reasons why modern .NET works the way it does (S01), through the patterns that exploit these capabilities for building maintainable enterprise applications (S02–S05), to the real-world boundary decisions that determine whether those patterns survive contact with production teams and changing requirements (S06).

The next question is what goes inside the domain layer — the inner ring that Clean Architecture protects and that hexagonal architecture shields from infrastructure. Chapter 05 addresses Domain-Driven Design: bounded contexts, ubiquitous language, aggregate design, domain events, and the modelling patterns that give business rules a home that is both expressive and testable. The architectural skeleton from this chapter provides the container, the composition mechanism, and the enforcement mechanisms; the next chapter fills it with the language and logic of the business domain, demonstrating how the boundaries enforced here enable the domain modelling patterns that follow.
