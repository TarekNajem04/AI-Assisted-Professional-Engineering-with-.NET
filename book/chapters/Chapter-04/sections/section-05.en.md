# Dependency Injection at Scale — When the Container Becomes the Architecture

## The Inversion That Inverts Everything

The real shock of dependency injection at enterprise scale is not that it decouples classes. It is that **the DI configuration itself becomes the system's most critical artifact** — more influential than the business logic it wires together. A single wrong lifetime registration in a three-hundred-service container will produce intermittent data corruption, race conditions that vanish under the debugger, and performance degradation that no profiler can attribute to a single culprit. The container is not plumbing. It is the blueprint.

This inversion of importance follows a predictable trajectory in .NET projects. Early in a system's life, the container is small — a dozen registrations in `Program.cs`, each one obvious, each dependency trivially traceable. The team adds services as features are built, and the registration file grows by accretion rather than by design. At around fifty registrations, the first mismatch appears: a `Scoped` repository injected into a `Singleton` service, harmless in single-user testing, catastrophic under concurrent load. At a hundred registrations, the container has become a hidden architecture — one that no diagram documents, no review examines, and no test validates. The failure is not in any individual class. It is in the graph that connects them.

The composition root is the only place where this graph is assembled, and it is also the place where the system is most fragile. Every service, every lifetime decision, every decorator, and every keyed registration flows through this single point. Treating it as routine plumbing — as a file to append to rather than an architecture to design — converts the most important artifact in the system into its least reviewed one. The sections that follow demonstrate both the failure modes this produces and the structural discipline that prevents them.

## The Framework

```mermaid id="diagram-04-06"
%%{init: {'theme': 'dark', 'themeVariables': { 'primaryColor': '#1a1a2e', 'primaryTextColor': '#e0e0e0', 'primaryBorderColor': '#16213e', 'lineColor': '#0f3460', 'secondaryColor': '#0f3460', 'tertiaryColor': '#533483', 'fontSize': '14px' }}}%%
graph TB
    subgraph DI_Container ["DI Container — Lifetime Resolution"]
        subgraph Registration ["Registration Layer"]
            R1["Singleton Services<br/>IServiceProvider"]
            R2["Scoped Services<br/>DbContext, UnitOfWork"]
            R3["Transient Services<br/>IEmailSender, IValidator"]
            R4["Keyed Services<br/>IStorage['azure']<br/>IStorage['local']"]
        end

        subgraph Decorator_Chain ["Decorator Chain Pipeline"]
            D1["Base Service<br/>OrderService"]
            D2["LoggingDecorator<br/>ILoggingDecorator<T>"]
            D3["CachingDecorator<br/>ICachingDecorator<T>"]
            D4["ValidationDecorator<br/>IValidationDecorator<T>"]
            D5["Final Resolved Instance"]
        end

        subgraph Lifetime_Rules ["Lifetime Compatibility"]
            LR1["Singleton → may depend on → Singleton"]
            LR2["Scoped → may depend on → Singleton or Scoped"]
            LR3["Transient → may depend on → Any Lifetime"]
            LR4["⚠ Scoped in Singleton = CAPTURED SCOPE (BUG)"]
        end
    end

    subgraph Module_DI ["Modular DI Registration"]
        M1["AuthModule DI<br/>AddAuthServices()"]
        M2["OrderModule DI<br/>AddOrderServices()"]
        M3["PaymentModule DI<br/>AddPaymentServices()"]
        M4["InfrastructureModule DI<br/>AddInfrastructureServices()"]
    end

    subgraph Resolution ["Resolution Path"]
        T1["ServiceRequest"]
        T2["ServiceResolver"]
        T3["Lifetime Check"]
        T4["Decorator Chain"]
        T5["Returned Instance"]
    end

    Registration --> D1
    D1 --> D2 --> D3 --> D4 --> D5
    Module_DI --> Registration
    T1 --> T2 --> T3 --> T4 --> T5

    classDef singleton fill:#1a1a2e,stroke:#e94560,stroke-width:2px,color:#e0e0e0
    classDef scoped fill:#0f3460,stroke:#0f9b8e,stroke-width:2px,color:#e0e0e0
    classDef transient fill:#533483,stroke:#a855f7,stroke-width:2px,color:#e0e0e0
    classDef keyed fill:#2d132c,stroke:#f59e0b,stroke-width:2px,color:#e0e0e0
    classDef warning fill:#3d0000,stroke:#ef4444,stroke-width:3px,color:#fca5a5

    class R1 singleton
    class R2 scoped
    class R3 transient
    class R4 keyed
    class LR4 warning
```

The diagram above reveals the structural reality: at scale, DI registration is not a setup step — it is a **layered system** with its own dependency graph, lifetime constraints, and failure modes. Every service in the container is subject to rules that, when violated, produce bugs invisible to standard testing.

Three structural observations follow directly from this diagram and shape everything else in the section. First, the registration layer and the resolution path are separable concerns: registrations define the graph, while resolution walks it. Confusing the two — believing a registration is "just a line of code" — leads teams to ignore the resolution path until it fails in production. Second, the lifetime rules are not suggestions. The compatibility matrix in the diagram is the exact specification that the default container enforces at runtime for validation, and the captured-scope warning is the single most expensive bug category in real systems. Third, the decorator chain is where cross-cutting concerns are given structure; a container without decorators forces those concerns back into business logic, which is precisely the coupling the section's Approach A demonstrates.

## C# Code: Two Approaches

### Approach A — The Monolith Registration (Anti-Pattern)

```csharp id="code-04-07"
// Target Framework: .NET 9.0
// Chapter: 04 | Section: 05
// Approach A: Single massive Program.cs — every service registered in one place,
// wrong lifetimes, no decorator chains, no modularity.

using Microsoft.EntityFrameworkCore;
using StackExchange.Redis;

var builder = WebApplication.CreateBuilder(args);

// --- Every single service dumped into one flat list ---

// DbContext registered as Singleton (WRONG — EF Core DbContext is NOT thread-safe)
builder.Services.AddSingleton<AppDbContext>(
    _ => new AppDbContext(builder.Configuration.GetConnectionString("Default")!));

// Repository depends on DbContext — but DbContext is Singleton while Repository is Scoped
// This means every Scoped request gets the SAME DbContext instance — data corruption
builder.Services.AddScoped<IOrderRepository, OrderRepository>();

// UnitOfWork also wrong — Singleton Scoped mix
builder.Services.AddSingleton<IUnitOfWork, EfUnitOfWork>();

// Services that should be Singleton are Transient (performance waste)
builder.Services.AddTransient<IConfiguration, ConfigurationManager>();
builder.Services.AddTransient<IEmailService, SmtpEmailService>();

// HttpClient registered as Transient — no connection pooling, port exhaustion risk
builder.Services.AddTransient<HttpClient>();

// Logging service registered as Singleton — but it holds per-request state
builder.Services.AddSingleton<ILoggingService, RequestLoggingService>();

// Payment service — registered as Transient but holds heavy resources
builder.Services.AddTransient<IPaymentService, StripePaymentService>();

// No keyed services — switching between payment providers requires manual logic
// No decorator chain — cross-cutting concerns handled inside business logic
// No health checks — no way to verify external dependency availability

var app = builder.Build();

app.MapGet("/orders/{id}", async (int id, IOrderRepository repo) =>
{
    // This IOrderRepository resolves a Scoped service that depends on a Singleton DbContext.
    // Under concurrent requests, DbContext state leaks between requests.
    var order = await repo.GetByIdAsync(id);
    return order is not null ? Results.Ok(order) : Results.NotFound();
});

app.MapPost("/orders", async (Order order, IOrderRepository repo, IUnitOfWork uow) =>
{
    repo.Add(order);
    await uow.SaveChangesAsync(); // UnitOfWork shares the same corrupted DbContext
    return Results.Created($"/orders/{order.Id}", order);
});

app.Run();
```

**What breaks in Approach A:**

1. **Singleton DbContext** — EF Core `DbContext` is not thread-safe. Concurrent HTTP requests sharing one instance corrupt `ChangeTracker` state, produce `InvalidOperationException`, and silently drop entity modifications.
2. **Transient HttpClient** — no connection pooling. Under load, the application exhausts available sockets, producing `SocketException` failures.
3. **Singleton ILoggingService** — holds per-request `CorrelationId` state. In concurrent traffic, one request's correlation ID overwrites another's, destroying audit trails.
4. **No decorator chain** — every service manually adds logging, caching, and validation inside its business logic, violating Single Responsibility.
5. **No health checks** — Stripe or database failures propagate as raw 500 errors with no diagnostic endpoint.

### Approach B — Modular Registration with Correct Lifetimes

```csharp id="code-04-08"
// Target Framework: .NET 9.0
// Chapter: 04 | Section: 05
// Approach B: Module-level DI with correct lifetimes, decorator chains,
// keyed services, factory pattern, Scrutor scanning, health checks.

using Microsoft.EntityFrameworkCore;
using Scrutor;

// ============================================================
// Module: Infrastructure
// ============================================================
public static class InfrastructureModule
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // DbContext correctly Scoped — one instance per HTTP request
        services.AddDbContext<AppDbContext>(options =>
            options.UseSqlServer(configuration.GetConnectionString("Default")));

        // HttpClient via factory — connection pooling, resilience, named clients
        services.AddHttpClient("ExternalApi", client =>
        {
            client.BaseAddress = new Uri(configuration["ApiBaseUrl"]!);
            client.Timeout = TimeSpan.FromSeconds(30);
        })
        .AddPolicyHandler(GetRetryPolicy())
        .AddPolicyHandler(GetCircuitBreakerPolicy());

        // Scrutor auto-registration — scan assembly for IDisposable, IScoped, ISingleton
        services.Scan(scan => scan
            .FromAssemblyOf<InfrastructureModule>()
            .AddClasses(classes => classes.WithAttribute<RegisterScopedAttribute>())
            .AsImplementedInterfaces()
            .WithScopedLifetime()
            .AddClasses(classes => classes.WithAttribute<RegisterSingletonAttribute>())
            .AsImplementedInterfaces()
            .WithSingletonLifetime()
        );

        return services;
    }

    private static IAsyncPolicy<HttpResponseMessage> GetRetryPolicy() =>
        HttpPolicyExtensions
            .HandleTransientHttpError()
            .WaitAndRetryAsync(3, attempt => TimeSpan.FromSeconds(Math.Pow(2, attempt)));

    private static IAsyncPolicy<HttpResponseMessage> GetCircuitBreakerPolicy() =>
        HttpPolicyExtensions
            .HandleTransientHttpError()
            .CircuitBreakerAsync(5, TimeSpan.FromSeconds(30));
}

// ============================================================
// Module: Orders
// ============================================================
public static class OrdersModule
{
    public static IServiceCollection AddOrders(this IServiceCollection services)
    {
        // Core service — Scoped, lives for one request
        services.AddScoped<IOrderService, OrderService>();

        // Repository — Scoped, shares DbContext lifetime (correct)
        services.AddScoped<IOrderRepository, OrderRepository>();

        // Decorator chain — wraps IOrderService with cross-cutting concerns
        // Order: Validation → Logging → Caching → base OrderService
        services.Decorate<IOrderService, ValidationOrderDecorator>();
        services.Decorate<IOrderService, LoggingOrderDecorator>();
        services.Decorate<IOrderService, CachingOrderDecorator>();

        return services;
    }
}

// ============================================================
// Module: Payments — Keyed Services (.NET 8+)
// ============================================================
public static class PaymentsModule
{
    public static IServiceCollection AddPayments(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Keyed services — resolve by key at runtime
        services.AddKeyedScoped<IPaymentProvider, StripePaymentProvider>(
            "stripe",
            (_, _) => new StripePaymentProvider(configuration["Stripe:ApiKey"]!));

        services.AddKeyedScoped<IPaymentProvider, PaypalPaymentProvider>(
            "paypal",
            (_, _) => new PaypalPaymentProvider(configuration["Paypal:ClientId"]!));

        // Factory pattern — keyed resolution with fallback logic
        services.AddScoped<IPaymentService, PaymentService>();

        return services;
    }
}

// ============================================================
// Module: Auth
// ============================================================
public static class AuthModule
{
    public static IServiceCollection AddAuthModule(this IServiceCollection services)
    {
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IClaimsProvider, JwtClaimsProvider>();
        return services;
    }
}

// ============================================================
// Decorator Chain Implementation
// ============================================================
public class CachingOrderDecorator : IOrderService
{
    private readonly IOrderService _inner;
    private readonly IDistributedCache _cache;

    public CachingOrderDecorator(IOrderService inner, IDistributedCache cache)
    {
        _inner = inner;
        _cache = cache;
    }

    public async Task<Order?> GetByIdAsync(int id)
    {
        var cached = await _cache.GetStringAsync($"order:{id}");
        if (cached is not null)
            return JsonSerializer.Deserialize<Order>(cached);

        var order = await _inner.GetByIdAsync(id);
        if (order is not null)
            await _cache.SetStringAsync($"order:{id}", JsonSerializer.Serialize(order));

        return order;
    }

    public async Task<Order> CreateAsync(Order order)
    {
        var created = await _inner.CreateAsync(order);
        await _cache.RemoveAsync($"orders:list");
        return created;
    }
}

public class LoggingOrderDecorator : IOrderService
{
    private readonly IOrderService _inner;
    private readonly ILogger<LoggingOrderDecorator> _logger;

    public LoggingOrderDecorator(IOrderService inner, ILogger<LoggingOrderDecorator> logger)
    {
        _inner = inner;
        _logger = logger;
    }

    public async Task<Order?> GetByIdAsync(int id)
    {
        _logger.LogInformation("OrderService.GetById called for OrderId={OrderId}", id);
        var sw = Stopwatch.StartNew();
        var result = await _inner.GetByIdAsync(id);
        sw.Stop();
        _logger.LogInformation("OrderService.GetById completed in {Elapsed}ms", sw.ElapsedMilliseconds);
        return result;
    }

    public async Task<Order> CreateAsync(Order order)
    {
        _logger.LogInformation("OrderService.Create called for CustomerId={CustomerId}", order.CustomerId);
        return await _inner.CreateAsync(order);
    }
}

public class ValidationOrderDecorator : IOrderService
{
    private readonly IOrderService _inner;
    private readonly IValidator<Order> _validator;

    public ValidationOrderDecorator(IOrderService inner, IValidator<Order> validator)
    {
        _inner = inner;
        _validator = validator;
    }

    public async Task<Order?> GetByIdAsync(int id)
        => await _inner.GetByIdAsync(id);

    public async Task<Order> CreateAsync(Order order)
    {
        var result = await _validator.ValidateAsync(order);
        if (!result.IsValid)
            throw new ValidationException(result.Errors);
        return await _inner.CreateAsync(order);
    }
}

// ============================================================
// Keyed Service Usage with Factory Pattern
// ============================================================
public class PaymentService : IPaymentService
{
    private readonly IServiceProvider _provider;

    public PaymentService(IServiceProvider provider) => _provider = provider;

    public async Task<PaymentResult> ProcessAsync(PaymentRequest request)
    {
        // Resolve keyed service at runtime based on request metadata
        var provider = request.ProviderKey switch
        {
            "stripe" => _provider.GetKeyedService<IPaymentProvider>("stripe"),
            "paypal" => _provider.GetKeyedService<IPaymentProvider>("paypal"),
            _ => throw new NotSupportedException($"Payment provider '{request.ProviderKey}' not supported")
        };

        return await provider.ChargeAsync(request.Amount, request.Currency);
    }
}

// ============================================================
// Program.cs — Composed Modules
// ============================================================
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddOrders();
builder.Services.AddPayments(builder.Configuration);
builder.Services.AddAuthModule();

// Health checks — verify external dependency availability
builder.Services.AddHealthChecks()
    .AddDbContextCheck<AppDbContext>("database")
    .AddRedis(builder.Configuration.GetConnectionString("Redis")!, "redis")
    .AddCheck<StripePaymentHealthCheck>("stripe");

builder.Services.AddControllers();

var app = builder.Build();

app.MapHealthChecks("/health", new HealthCheckOptions
{
    ResponseWriter = UIResponseWriter.WriteHealthCheckUIResponse
});

app.MapControllers();
app.Run();
```

**What Approach B solves:**

1. **Correct Scoped DbContext** — one instance per request, no thread-safety violations.
2. **HttpClient via factory** — connection pooling, retry policies, circuit breakers. No port exhaustion.
3. **Scrutor scanning** — attribute-based auto-registration eliminates manual registration drift.
4. **Decorator chain** — cross-cutting concerns (logging, caching, validation) separated from business logic. Each decorator is independently testable.
5. **Keyed services** — runtime provider selection without conditional logic buried in business code.
6. **Health checks** — `/health` endpoint exposes database, Redis, and Stripe availability to orchestrators.

## Operational Implications

### Decorator Ordering Is Not Cosmetic

Scrutor's `Decorate` and `DecorateAll` resolve decorators in registration order. Registering caching before logging means cache hits never produce log entries. Registering validation after caching means invalid data enters the cache. The order must match the desired execution flow: **validation → authorization → logging → caching → base service**. This is a pipeline, and getting it wrong produces silent behavioral bugs.

### Lifetime Mismatch Is the Most Dangerous Bug

A `Scoped` service injected into a `Singleton` captures the first request's `IServiceScope`. All subsequent requests share that captured scope — its `DbContext`, its `HttpContext`, its cached state. This produces intermittent data corruption that disappears when you add logging (which changes timing) and reappears under production load. The only reliable defense is **architectural**: singleton services must never depend on scoped services. When this is unavoidable, use `IServiceScopeFactory` to create scopes explicitly.

### Factory Pattern with DI

The factory pattern resolves the tension between DI's static registration and runtime-dependent instantiation. `IHttpClientFactory`, `IDbContextFactory<T>`, and keyed services all follow this pattern. The key principle: the factory itself is injected via DI, but the instances it creates are resolved by the factory's internal logic. This keeps DI as the composition root while allowing dynamic behavior.

### Open Generics and Registration Strategy

Generic services are where the default container reveals its limits most clearly. Registering an open generic such as `ICommandHandler<TCommand, TResult>` requires care: `AddTransient(typeof(IObserver<>), typeof(Observer<>))` works, but decorating an open generic does not — the default container has no `Decorate` for open generics, and keyed open generics arrived only in .NET 8. Teams facing this combination have two realistic paths. The first is to close the generic at registration time by enumerating the known command types and registering a concrete closure for each; this is explicit, reviewable, and keeps the default container. The second is to adopt a container that supports open-generic decoration natively. The choice is a cost-benefit decision, and it should be made deliberately at the start of a vertical slice implementation, not retrofitted when the container fails to resolve a stack of decorators.

### Container Validation at Startup

The default container exposes `ValidateOnBuild` and `ValidateScopes` flags, and production systems should enable both — but they are not a substitute for architectural review. `ValidateOnBuild` catches missing registrations and unsatisfied constructor dependencies at startup, before a single request arrives. `ValidateScopes` surfaces captured-scope conditions by throwing when a `Singleton` resolves a `Scoped` service during application construction. Both flags shift the cost of discovery from production incidents to the development cycle, where the failure is cheap. In addition to container validation, teams should add an explicit startup check that walks the graph and verifies the lifetime compatibility matrix for every registered pair. This makes the container's rules part of the build pipeline rather than a runtime surprise. The cost of these checks is a few seconds at startup; the cost of skipping them is measured in pager rotations.

### Multi-Tenant DI Configuration

Multi-tenant applications register per-tenant services through `IServiceProvider` isolation. Options include:

- **`AddScoped` with tenant key** — resolve tenant-specific implementations from a scoped provider keyed by tenant.
- **Nested `IServiceCollection`** — each tenant gets its own registration set, merged at resolution time.
- **`IOptions<T>` per tenant** — configure options with `IOptionsSnapshot<T>` for per-request tenant resolution.

The critical constraint: tenant identity must be established early in the pipeline (middleware, not service resolution) to avoid ambient tenant data leaking between requests.

### Diagnosing Captured Scopes

When a captured scope slips past `ValidateScopes` — the flag only protects scopes created through `IServiceScopeFactory`, not those captured by a long-lived service — the symptoms are maddeningly inconsistent. The system works on a developer machine, fails under load, and produces errors that reference objects no longer in the caller's call stack. The reliable diagnostic procedure has three steps. First, reproduce with `ValidateScopes` enabled in a staging environment under concurrent load, because the bug is a race between request lifetimes. Second, audit every `Singleton` constructor for `Scoped` parameters, since captured scopes enter through constructors, never through properties. Third, search for `IServiceProvider` stored in fields of singleton services; a provider captured this way can resolve scoped services outside any request context, and its disposal graph is unknowable. Each step narrows the graph to the specific edge that violates the lifetime matrix, turning a ghost bug into a two-line fix.

### DI Container Selection Matters

`Microsoft.Extensions.DependencyInjection` is the default, but it lacks scoped-decorator resolution, open-generic decoration, and advanced interceptors. Third-party containers — **Autofac**, **SimpleInjector**, **Lamar** — provide these features at the cost of additional dependency and team knowledge. The decision is architectural: if the application needs decorator chains, open-generic registration, or property injection, the default container is insufficient. Choose deliberately.

### The Review Checklist

Because the container is a hidden architecture, it deserves the same review discipline as any other architectural layer. Before merging a change that touches registrations, verify four properties. **Completeness**: every dependency an application service exposes is registered, and nothing depends on a concrete type that bypasses the composition root. **Lifetime correctness**: every edge in the graph satisfies the compatibility matrix, with no `Scoped` under a `Singleton`. **Deployability**: the container builds cleanly on an empty machine, meaning no registration depends on ambient state such as a database connection or a file that exists only in the developer's environment. **Observability**: the container exposes enough metadata — registered services, resolved scopes, decorated chains — for an operator to answer "what actually runs here?" without reading source. A team that runs this checklist in code review catches the majority of container defects before they compile.

## Comparison Table

| Concept | Lifetime Dependency Rule | Consequence of Violation |
|---|---|---|
| **Singleton → Singleton** | Safe | None — both exist for application lifetime |
| **Scoped → Singleton** | Safe | None — scoped lifetime is shorter |
| **Transient → Any** | Safe | None — transient is shortest lifetime |
| **Scoped → Scoped** | Safe within same scope | None — same request shares the scope |
| **Singleton → Scoped** | UNSAFE | Captured scope, data corruption, non-deterministic bugs |
| **Singleton → Transient** | UNSAFE | Captured transient, stale state across requests |

| Pattern | Decorator | Inheritance | Middleware |
|---|---|---|---|
| **Cross-cutting concerns** | Excellent — each concern is a separate class | Poor — base class accumulates responsibilities | HTTP-layer only |
| **Open for extension** | Add new decorator without modifying base | Requires modifying base class or creating new subclass | Add new middleware without modifying others |
| **Testability** | Each decorator testable in isolation | Base class testing requires all inherited behavior | Requires full pipeline setup |
| **Composability** | Stack dynamically at registration | Fixed at compile time | Ordered in pipeline |
| **DI integration** | Native via `Decorate()` | Manual — base class injection | Native via `IApplicationBuilder.Use()` |
| **Performance** | Minimal overhead per decoration | No additional allocation | Minimal — pipeline is pre-compiled |

## Transition to Section 06

Section 06 addresses the configuration layer that DI containers consume: Options pattern, `IConfiguration` binding, environment-specific overrides, and secrets management — the data that flows through the wires DI provides.
