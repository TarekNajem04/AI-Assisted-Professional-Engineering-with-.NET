# Section 04 — Separation of Concerns: Module Boundaries and Feature Slices

## The Enforcement Gap

Separation of concerns is the most frequently cited and least consistently enforced principle in software architecture. Teams reference it in design documents, label their folders with it, and invoke it during code reviews — yet the structural mechanisms that make it enforceable at compile time are absent from most .NET codebases. The result is predictable: concerns separate cleanly in the first weeks of a project, then converge under delivery pressure into a tangled graph where every change ripples across multiple layers, features, and ownership boundaries.

The root cause is that SoC is a principle, not a mechanism. A principle tells you what to achieve. A mechanism tells you how to enforce it when deadlines, turnover, and accumulating complexity create pressure to bypass it. Without mechanism, SoC degrades into a folder convention that each developer interprets according to personal preference — and personal preferences diverge under pressure. The codebase claims separation of concerns in its README but practices it only in areas where a senior developer happened to enforce it.

This section establishes the mechanisms that make separation of concerns structurally enforceable in .NET: feature-based folder structures, vertical slice architecture, module-level dependency injection, and the shared kernel governance patterns that prevent feature modules from undermining each other's boundaries. The argument is that SoC is best enforced not through documentation or convention (which erode under time pressure), but through compile-time project references and dependency injection registrations (which cannot be bypassed without a build error).

---

## The Framework: Layer-Based vs. Feature-Based Organization

```mermaid id="diagram-04-05"
flowchart TB
    subgraph LAYER ["Layer-Based — Code Scattered by Technical Role"]
        direction TB
        L1["Controllers/"]
        L2["Services/"]
        L3["Repositories/"]
        L4["Models/"]
        L5["Validators/"]
        L1 --- L1a["OrderController"]
        L1 --- L1b["ProductController"]
        L2 --- L2a["OrderService"]
        L2 --- L2b["ProductService"]
        L3 --- L3a["OrderRepository"]
        L3 --- L3b["ProductRepository"]
        L4 --- L4a["Order"]
        L4 --- L4b["Product"]
        L5 --- L5a["OrderValidator"]
        L5 --- L5b["ProductValidator"]
    end

    subgraph FEATURE ["Feature-Based — Code Grouped by Domain Concept"]
        direction TB
        F1["Orders/"]
        F2["Products/"]
        F1 --- F1a["OrderController"]
        F1 --- F1b["OrderService"]
        F1 --- F1c["OrderRepository"]
        F1 --- F1d["Order Entity + DTOs"]
        F1 --- F1e["OrderValidator"]
        F2 --- F2a["ProductController"]
        F2 --- F2b["ProductService"]
        F2 --- F2c["ProductRepository"]
        F2 --- F2d["Product Entity + DTOs"]
    end

    LAYER -.->|"restructure by\nconcept"| FEATURE

    style LAYER fill:#3a1a1a,stroke:#ff4a4a,color:#fff
    style FEATURE fill:#1a3a1a,stroke:#4aff4a,color:#fff
```

The diagram depicts two organizational models for the same codebase. The layer-based model groups code by technical role: every controller in `Controllers/`, every service in `Services/`, every repository in `Repositories/`. The feature-based model groups code by domain concept: everything related to Orders in `Orders/`, everything related to Products in `Products/`. The structural difference is not cosmetic — it determines how quickly a developer can locate relevant code, how cleanly a pull request maps to a single feature, and how safely a change can be made without unintended side effects.

The layer-based structure has one genuine advantage: discoverability by technical role. If you need all controllers, you look in `Controllers/`. The cost is that related code is scattered: an `OrderController` in `Controllers/`, an `OrderService` in `Services/`, an `OrderRepository` in `Repositories/`, an `Order` entity in `Models/`, and an `OrderValidator` in `Validators/`. Understanding the full behavior of the Order feature requires navigating five folders and examining five files, switching mental context between presentation logic, business logic, data access, domain model, and validation with each navigation step.

The feature-based structure inverts this. Everything related to Orders lives in `Orders/`. A developer modifying the Order feature works in one directory. A pull request that modifies the `Orders/` folder is unambiguously a change to the Order feature. Code review becomes localized, bug fixes become bounded, and onboarding new developers becomes a matter of exploring one folder per feature rather than mapping scattered fragments across the entire solution.

---

## C# A/B Code: Layered Scattering vs. Feature-Based Module DI

**Approach A — Layered scattering.** The Order feature's code is distributed across five folders. The composition root must know about every concrete type in every layer.

```csharp id="code-04-05"
// Target Framework: .NET 9.0
// Chapter: 04 | Section: 04
//
// Approach A — Layered scattering (anti-pattern).
// The Order feature's components are scattered across Controllers/, Services/,
// Repositories/, and Models/. The composition root registers everything globally.
// Every layer depends on every other layer through concrete types.

// ── Controllers/OrderController.cs ───────────────────────────────────
// Presentation depends on a concrete service — not an interface.
public class OrderController : ControllerBase
{
    private readonly OrderService _service;

    public OrderController(OrderService service)
    {
        _service = service;
    }

    [HttpPost("orders")]
    public async Task<IActionResult> PlaceOrder([FromBody] PlaceOrderRequest request)
    {
        var result = await _service.PlaceOrderAsync(request);
        return Ok(result);
    }
}

// ── Services/OrderService.cs ─────────────────────────────────────────
// Business logic depends on a concrete repository — not an interface.
public class OrderService
{
    private readonly OrderRepository _repository;
    private readonly AppDbContext _dbContext;

    public OrderService(OrderRepository repository, AppDbContext dbContext)
    {
        _repository = repository;
        _dbContext = dbContext;
    }

    public async Task<OrderResult> PlaceOrderAsync(PlaceOrderRequest request)
    {
        var order = new Order(request.CustomerId, request.Items);
        _dbContext.Orders.Add(order);
        await _dbContext.SaveChangesAsync();
        return new OrderResult(order.Id, order.Total);
    }
}

// ── Repositories/OrderRepository.cs ──────────────────────────────────
// Data access is tightly coupled to EF Core — no interface boundary.
public class OrderRepository
{
    private readonly AppDbContext _dbContext;

    public OrderRepository(AppDbContext dbContext) => _dbContext = dbContext;

    public async Task<Order?> GetByIdAsync(Guid id) =>
        await _dbContext.Orders.FindAsync(id);
}

// ── Models/Order.cs ──────────────────────────────────────────────────
// Domain entity mixed into a shared Models folder with no ownership.
public class Order
{
    public Guid Id { get; set; }
    public Guid CustomerId { get; set; }
    public List<OrderItem> Items { get; set; } = new();
    public decimal Total => Items.Sum(i => i.Price * i.Quantity);
}

// ── Program.cs — The Problematic Composition Root ────────────────────
// The host must reference every concrete type. Adding a new feature
// requires modifying this central file.
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("Default")));
builder.Services.AddScoped<OrderService>();
builder.Services.AddScoped<OrderRepository>();

var app = builder.Build();
```

The structural problems in Approach A are compounding. The `OrderController` depends on a concrete `OrderService`, not an interface — so the controller cannot be tested without the real service. The `OrderService` depends on a concrete `OrderRepository` and a concrete `AppDbContext` — so the service cannot be tested without the database. The composition root registers every concrete type globally — so adding a new feature requires modifying a central file that every other developer also modifies. The Order feature's code is scattered across four folders, which means understanding the feature's full behavior requires navigating the entire solution.

**Approach B — Feature-based module DI.** Each feature module owns its service registrations. The composition root orchestrates; the modules declare.

```csharp id="code-04-06"
// Target Framework: .NET 9.0
// Chapter: 04 | Section: 04
//
// Approach B — Feature-based structure with module-level DI.
// The Order feature's components live in Orders/. The module registers
// its own services. The host calls AddOrdersModule() and trusts the module.

// ── Orders/OrderController.cs ────────────────────────────────────────
// Presentation depends on a handler interface — not a concrete service.
public class OrderController : ControllerBase
{
    private readonly IMediator _mediator;

    public OrderController(IMediator mediator) => _mediator = mediator;

    [HttpPost("orders")]
    public async Task<IActionResult> PlaceOrder([FromBody] PlaceOrderRequest request)
    {
        var result = await _mediator.Send(request);
        return Ok(result);
    }
}

// ── Orders/PlaceOrder/PlaceOrderHandler.cs ───────────────────────────
// Handler depends only on domain abstractions.
public class PlaceOrderHandler
    : IRequestHandler<PlaceOrderRequest, OrderResult>
{
    private readonly IOrderRepository _repository;
    private readonly IEventPublisher _events;

    public PlaceOrderHandler(IOrderRepository repository, IEventPublisher events)
    {
        _repository = repository;
        _events = events;
    }

    public async Task<OrderResult> Handle(
        PlaceOrderRequest request, CancellationToken ct)
    {
        var order = new Order(request.CustomerId, request.Items);
        await _repository.AddAsync(order, ct);
        await _events.PublishAsync(new OrderPlacedEvent(order.Id), ct);
        return new OrderResult(order.Id, order.Total);
    }
}

// ── Orders/OrdersModuleExtensions.cs ─────────────────────────────────
// The module owns its DI registrations completely.
public static class OrdersModuleExtensions
{
    public static IServiceCollection AddOrdersModule(
        this IServiceCollection services)
    {
        services.AddScoped<IRequestHandler<PlaceOrderRequest, OrderResult>,
            PlaceOrderHandler>();
        services.AddScoped<IRequestHandler<CancelOrderRequest, bool>,
            CancelOrderHandler>();
        services.AddScoped<IRequestHandler<GetOrderByIdRequest, OrderDto>,
            GetOrderByIdHandler>();
        services.AddScoped<IRequestHandler<SearchOrdersRequest, PagedResult<OrderDto>>,
            SearchOrdersHandler>();
        services.AddScoped<IOrderRepository, EfCoreOrderRepository>();
        services.AddScoped<IEventPublisher, InMemoryEventPublisher>();
        services.AddScoped<IValidator<PlaceOrderRequest>,
            PlaceOrderRequestValidator>();
        return services;
    }
}

// ── Products/ProductsModuleExtensions.cs ─────────────────────────────
// A second module, fully independent.
public static class ProductsModuleExtensions
{
    public static IServiceCollection AddProductsModule(
        this IServiceCollection services)
    {
        services.AddScoped<IRequestHandler<GetProductRequest, ProductDto>,
            GetProductHandler>();
        services.AddScoped<IRequestHandler<UpdateStockRequest, bool>,
            UpdateStockHandler>();
        services.AddScoped<IProductRepository, EfCoreProductRepository>();
        return services;
    }
}

// ── Program.cs — The Clean Composition Root ──────────────────────────
// The host references zero concrete types. Each module encapsulates
// its own dependencies. Adding a feature means adding one line here.
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOrdersModule();
builder.Services.AddProductsModule();
builder.Services.AddInfrastructureServices(builder.Configuration);

var app = builder.Build();
```

The structural improvement in Approach B is precise. The `OrderController` depends on `IMediator` — a single abstraction — not on any concrete service. The `PlaceOrderHandler` depends on `IOrderRepository` and `IEventPublisher` — domain interfaces — not on EF Core or any infrastructure type. The `OrdersModuleExtensions` registers every service the Orders module needs, and the host calls `AddOrdersModule()` without knowing what concrete types the module provides. Adding a new feature module means creating one new extension method and adding one line to `Program.cs`. The host file does not grow proportionally with the codebase.

---

## Operational Implications

The transition from layered scattering to feature-based module DI has four operational consequences that compound over time.

**Vertical slices.** Each use case within a feature becomes an independent slice through the application stack: its own handler, its own DTOs, its own validation rules, its own mapping logic. Slices do not share code except through the domain layer. This isolation means that changing `PlaceOrder` cannot accidentally affect `SearchOrders` — they share no code, no pipeline, and no validation rules. The diagnostic path from a failing test to the root cause is as short as possible, which is a significant operational advantage in large codebases with hundreds of tests.

**MediatR pipeline behaviors.** Cross-cutting concerns — validation, logging, performance monitoring, transaction management — execute as pipeline behaviors that wrap every handler invocation without coupling the handler to those concerns. A `PlaceOrderHandler` contains only business logic; validation, logging, and metric recording are handled by `IPipelineBehavior<TRequest, TResponse>` implementations registered in the module's DI configuration. Adding a new audit behavior requires registering one class; changing the validation strategy requires modifying one behavior. Cross-cutting concerns evolve independently of business logic.

**Module-level DI.** Each module owns its service registrations. The host orchestrates; the modules declare. This encapsulation prevents invisible cross-module dependencies: the Orders module cannot resolve a service registered by the Products module through the container. Cross-module communication must go through shared domain abstractions — domain events, shared interfaces, or a message bus. This constraint prevents the creation of dependency graphs that undermine the separation the feature-based structure is designed to enforce.

**Interface ownership.** The consumer defines the interface; the provider implements it. The Orders module defines `IOrderRepository`; the Infrastructure layer implements `EfCoreOrderRepository`. This prevents the common anti-pattern where a shared "Contracts" project accumulates hundreds of interfaces used by only one consumer. Each interface reflects the actual needs of its consumer, not the hypothetical needs of all possible consumers — Interface Segregation Principle applied at the module level.

---

## Comparison Table

| Property | Layer-Based | Feature-Based | Vertical Slices |
|---|---|---|---|
| **Code grouping** | By technical role (Controllers/, Services/) | By domain concept (Orders/, Products/) | By operation (PlaceOrder, SearchOrders) |
| **Feature locality** | Scattered across 4–5 folders | Concentrated in one folder | Concentrated in one handler + supporting types |
| **Cross-feature coupling** | High (shared services, shared DbContext) | Low (shared domain interfaces only) | Minimal (shared domain layer only) |
| **Test isolation** | Low (tests depend on shared infrastructure) | Medium (module-level test setup) | High (each slice has independent test class) |
| **DI composition** | Centralized — host registers all concrete types | Decentralized — each module registers its own | Decentralized — each slice registers its own |
| **Code duplication** | Minimal (shared services) | Low (shared domain abstractions) | Intentional (each slice owns its query logic) |
| **Cross-cutting concerns** | In handlers (mixed with business logic) | Pipeline behaviors or decorators | Pipeline behaviors (MediatR) |
| **Onboarding clarity** | Clear by technical role | Clear by domain concept | Clear by operation |
| **Merge conflict frequency** | High (Program.cs, shared services) | Low (module boundaries) | Lowest (complete operation isolation) |
| **Best suited for** | Small CRUD applications | Medium-to-large domain-rich systems | Systems with divergent operation characteristics |

The table does not prescribe one approach. The appropriate structure depends on system complexity, team size, and the degree of divergence between operations. Most production .NET applications that have moved beyond simple CRUD use a hybrid: horizontal layers at the top level (Presentation → Application → Domain → Infrastructure), feature-based organization within the Application layer, and vertical slices within each feature for operations that have significantly different performance, caching, or consistency requirements.

---

## When to Split Vertically vs. Horizontally

The decision is not binary. The practical guideline: if the operations within a feature have significantly different performance characteristics, different caching strategies, or different consistency requirements, split vertically — each operation as an independent slice. If the operations share the same pipeline characteristics and differ only in business logic, split horizontally — shared pipeline, different handlers.

The hybrid approach provides structural clarity at the top level (layer structure maps the architecture) and operational flexibility at the use case level (feature folders map the domain). A new developer navigates the codebase at either level of abstraction without needing to understand the full system complexity upfront.

Separation of concerns operates at three hierarchical levels: layer separation (Presentation from Application from Domain from Infrastructure), feature separation (Orders from Products from Customers), and operation separation (PlaceOrder from SearchOrders from CancelOrder). Each level builds on the one above it. Effective feature separation requires effective layer separation first — features that span multiple layers without clear boundaries become tangled. Effective operation separation requires effective feature separation first — operations within a feature that share no common boundary become duplicated and inconsistent. The discipline required at each level increases with depth, but so does the payoff: operation-level separation produces the most testable, most maintainable, and most isolated code in the system.

---

## Feature Folders as Encapsulation Boundaries

In a well-structured feature-based architecture, the feature folder is an encapsulation boundary — not merely an organizational convenience. The files within the folder are the feature's implementation. The interfaces the feature exposes (handler request and response types, public service interfaces) are its public API. The handler implementations, validators, and mapping logic are its private implementation.

Features should not reference each other's internal types. If the Orders feature needs product information, it depends on an interface in the Domain layer (`IProductRepository`) or on a shared contract (`ProductDto`), not on `ProductHandler` or `ProductService` directly. Cross-feature dependencies through internal types create invisible coupling that defeats the isolation the feature-based structure provides.

The enforcement mechanism depends on scale. If each feature is a separate project, the project reference graph encodes allowed dependencies at compile time. If features are folders within a single project, encapsulation is enforced by convention and code review — weaker enforcement that relies on team discipline. For large teams or long-lived codebases, project-based enforcement is significantly more reliable because it does not depend on human vigilance under deadline pressure.

---

## Shared Kernel Governance

The shared kernel — the Domain project containing entities, value objects, domain events, and shared interfaces — is the most architecturally sensitive component in a feature-based system. Every module depends on it. Changes to shared types propagate to every consumer. Without governance, the shared kernel becomes the integration point where separation of concerns collapses: modules add types to the shared kernel to avoid defining proper interfaces, the kernel grows to include types used by only one module, and the compile-time boundary that separates modules erodes into a de facto shared namespace.

Governance rules: the shared kernel contains only types that at least two modules consume. A type used by a single module belongs in that module. Interface definitions belong to the consumer module, not the shared kernel, unless the interface is consumed by multiple modules. Domain events published across module boundaries belong in the shared kernel. Domain events consumed by only one module belong in the publishing module. These rules are enforced through code review and architectural tests (NetArchTest rules that verify the dependency graph at build time).

---

## The Modular Monolith Pattern

Feature-based structure with module-level DI and shared kernel governance produces the Modular Monolith: a single deployment unit composed of internally independent modules. Each module has its own DI registrations, its own internal structure, and its own encapsulation boundary. Modules communicate through domain events or shared interfaces — never through internal types.

The Modular Monolith is not a compromise between a monolith and microservices. It is a distinct architectural pattern that provides the operational simplicity of a single deployment (one process, one database, one CI/CD pipeline) with the structural independence of microservices (module-level ownership, isolated development, replaceable implementations). When a module needs to be extracted into a separate service later, the module boundary already exists — the extraction is a deployment concern, not a refactoring exercise.

The structural properties that make this pattern effective: each module can be developed, tested, and reviewed independently. The host application composes modules through their public extension methods. The shared kernel enforces the contract surface between modules. Pipeline behaviors apply cross-cutting concerns consistently without coupling handlers to infrastructure. The result is a system that scales organizationally (team ownership per module) without the operational overhead of distributed systems (network latency, eventual consistency, service discovery).

---

## Transition to Section 05

The separation of concerns mechanisms in this section — feature-based structures, vertical slices, module-level DI — create enforceable and testable boundaries between features. But the DI registrations that power these boundaries are themselves a source of complexity at scale. When a system has dozens of modules, each registering hundreds of services, the DI configuration becomes a significant maintenance concern that requires its own organizational strategy. Section 05 addresses this directly by examining advanced dependency injection patterns in .NET: decorator chains for cross-cutting concerns, open generics for generic service registration, keyed services for named implementations, and the relationship between DI container design decisions and testability at enterprise scale.
