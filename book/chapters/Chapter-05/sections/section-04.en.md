# Section 04 — Aggregates and Consistency Boundaries

## The Scattered Invariant Problem

A .NET team builds an order management system. The Sales context has an `Order` entity with an `OrderLine` collection. A business rule states that an order cannot contain more than twenty line items. The engineers implement this rule as a validation check in the API controller, the application service, and the repository — three separate locations that each enforce the same invariant independently.

One day, a bug surfaces: a user adds the twenty-first line item through a bulk import endpoint that bypasses all three validation points. The invariant was violated not because the rule was wrong, but because the rule was scattered across multiple locations instead of being enforced at a single, structural boundary.

This is the scattered invariant problem: business rules that should be enforced at a single point of control are instead distributed across multiple layers, each independently checking the same condition. The distribution creates gaps — paths through the code that bypass validation — and those gaps are exploitable by new code paths, bulk operations, and integration points that the original engineers did not anticipate.

The aggregate solves this problem by defining a structural boundary around a cluster of entities that must be treated as a single unit for data changes. All invariants within the aggregate must be satisfied at the end of every transaction, and the only entry point for modifications is the aggregate root.

The aggregate concept builds directly on bounded contexts from Section 03. Bounded contexts define where models live — which team owns which concepts. Aggregates define how models behave within a bounded context — which entities must be loaded together, which invariants must be enforced, and what transaction scope is required. Without aggregates, bounded contexts provide structural separation but no consistency discipline within each context.

The relationship between bounded contexts and aggregates mirrors the relationship between a country and its legal system. The bounded context is the border — it determines which laws (models) apply within its territory. The aggregate is the legal jurisdiction — within the bounded context, it defines which entities must be judged together and which rules apply to them as a unit. A bounded context without aggregates is a territory without courts: the border exists, but there is no mechanism for enforcing the rules that should apply within it.

---

## What Aggregates Are

An aggregate is a cluster of domain objects — entities and value objects — that can be treated as a single unit for data changes. The aggregate has one designated entry point: the aggregate root. All external code interacts with the aggregate exclusively through the root. No external code may directly modify entities or value objects inside the aggregate.

The aggregate root is not merely a convenience wrapper. It is the enforcement mechanism for the aggregate's invariants. Every method on the root that modifies internal state must validate the invariants before allowing the change. If the change would violate an invariant, the root throws an exception and the change is rejected.

The aggregate defines the consistency boundary: all invariants within the aggregate must be satisfied at the end of every transaction. This means that the aggregate is always in a valid state — there is no point in time where the aggregate violates its invariants, because every modification goes through the root, which enforces the invariants.

```mermaid id="diagram-05-05"
graph TD
    subgraph AGGREGATE ["Order Aggregate"]
        ROOT["Order (Root)\n- OrderId\n- CustomerId\n- OrderLines\n- ShippingAddress\n+ AddLine()\n+ RemoveLine()\n+ CalculateTotal()"]
        LINE1["OrderLine 1\n- ProductId\n- Quantity\n- UnitPrice"]
        LINE2["OrderLine 2\n- ProductId\n- Quantity\n- UnitPrice"]
        LINE3["OrderLine 3\n- ProductId\n- Quantity\n- UnitPrice"]
        ADDR["ShippingAddress (Value Object)\n- Street\n- City\n- PostalCode"]
    end

    ROOT --- LINE1
    ROOT --- LINE2
    ROOT --- LINE3
    ROOT --- ADDR

    EXT["External Code"] -->|"Only through root"| ROOT

    style ROOT fill:#1a3a1a,stroke:#4aff4a,color:#fff
    style LINE1 fill:#1a1a3a,stroke:#4a4aff,color:#fff
    style LINE2 fill:#1a1a3a,stroke:#4a4aff,color:#fff
    style LINE3 fill:#1a1a3a,stroke:#4a4aff,color:#fff
    style ADDR fill:#3a3a1a,stroke:#ffff4a,color:#fff
    style EXT fill:#3a1a1a,stroke:#ff4a4a,color:#fff
```

The diagram shows the Order aggregate with the Order root as the single entry point. External code can only interact with the aggregate through the root — it cannot directly access `OrderLine` entities or the `ShippingAddress` value object. The root enforces all invariants when methods like `AddLine()` are called.

---

## Aggregate Roots in .NET

In .NET, the aggregate root is a class that encapsulates its internal entities and value objects. The collection of internal entities is typically a private `List<T>` exposed as a read-only `IReadOnlyList<T>`. External code can read the collection but can only modify it through methods on the root.

```csharp id="code-05-04"
// Target Framework: .NET 9.0
// Chapter: 05 | Section: 04
// book/chapters/chapter-05/sections/section-04.en.md
//
// An Order aggregate root with encapsulated OrderLine collection,
// invariant enforcement, and repository that loads/saves the whole
// aggregate — never individual lines.

public sealed class Order
{
    private readonly List<OrderLine> _lines = new();
    private const int MaxLineItems = 20;

    public OrderId Id { get; }
    public CustomerId CustomerId { get; }
    public ShippingAddress ShippingAddress { get; private set; }
    public IReadOnlyList<OrderLine> Lines => _lines.AsReadOnly();
    public Money TotalPrice => CalculateTotal();

    private Order(OrderId id, CustomerId customerId)
    {
        Id = id;
        CustomerId = customerId;
    }

    public static Order Create(CustomerId customerId, ShippingAddress address)
    {
        return new Order(OrderId.CreateUnique(), customerId)
        {
            ShippingAddress = address
        };
    }

    public void AddLine(Product product, int quantity)
    {
        if (_lines.Count >= MaxLineItems)
            throw new InvalidOperationException(
                $"Order cannot contain more than {MaxLineItems} lines");

        if (quantity <= 0)
            throw new ArgumentOutOfRangeException(nameof(quantity),
                "Quantity must be positive");

        if (_lines.Any(l => l.ProductId == product.Id))
            throw new InvalidOperationException(
                "Product already exists in order");

        _lines.Add(new OrderLine(product.Id, quantity, product.Price));
    }

    public void RemoveLine(ProductId productId)
    {
        var line = _lines.FirstOrDefault(l => l.ProductId == productId)
            ?? throw new InvalidOperationException(
                "Product not found in order");
        _lines.Remove(line);
    }

    private Money CalculateTotal()
    {
        return _lines.Aggregate(
            Money.Zero,
            (sum, line) => sum + line.LineTotal);
    }
}

public sealed class OrderLine
{
    public ProductId ProductId { get; }
    public int Quantity { get; }
    public Money UnitPrice { get; }
    public Money LineTotal => UnitPrice * Quantity;

    internal OrderLine(ProductId productId, int quantity, Money unitPrice)
    {
        ProductId = productId;
        Quantity = quantity;
        UnitPrice = unitPrice;
    }
}

// Repository that loads and saves the entire aggregate
public interface IOrderRepository
{
    Task<Order?> GetByIdAsync(OrderId id);
    Task SaveAsync(Order order);
}

public sealed class OrderRepository : IOrderRepository
{
    private readonly ApplicationDbContext _context;

    public OrderRepository(ApplicationDbContext context)
        => _context = context;

    public async Task<Order?> GetByIdAsync(OrderId id)
    {
        return await _context.Orders
            .Include(o => o.Lines)
            .FirstOrDefaultAsync(o => o.Id == id);
    }

    public async Task SaveAsync(Order order)
    {
        _context.Orders.Update(order);
        await _context.SaveChangesAsync();
    }
}
```

The `Order` class enforces invariants at the aggregate root level. The `AddLine()` method checks three conditions: the maximum line count, positive quantity, and no duplicate products. These checks cannot be bypassed because there is no other way to add a line to the order. The repository loads and saves the entire aggregate — it never persists individual `OrderLine` objects independently.

---

## Why AI Bypasses Aggregate Roots

AI-generated code tends to operate on individual entities directly. Given a requirement to add a line to an order, AI generates code that creates an `OrderLine` object and adds it directly to the collection — bypassing the aggregate root's invariants entirely.

The reason is structural: AI sees a `List<OrderLine>` property and generates code that calls `Add()` on it. The AI does not recognise that the collection is private and should only be modified through the root, because the AI does not understand the business invariants that the root enforces.

The consequence is code that violates invariants silently. The `OrderLine` is added, the database is updated, and the invariant violation is only discovered later — during a business operation that expects fewer than twenty lines, or during an audit that finds duplicate products.

The aggregate discipline counters this by making the only access path through the root. When the collection is private and the only public modification method is `AddLine()` on the root, AI-generated code that tries to bypass the root will fail to compile. The structural constraint is enforced by the type system, not by documentation.

This is the same principle that bounded contexts apply at the context level: structural constraints that prevent undesirable behaviour regardless of who writes the code — human or AI. At the context level, project references enforce dependency direction. At the aggregate level, access modifiers and encapsulation enforce invariant boundaries. Both levels use the same strategy: make the correct behaviour the only behaviour the type system permits.

---

## Choosing Aggregate Boundaries

The boundary of an aggregate is a design decision that determines transaction scope, concurrency behaviour, and data integrity. An aggregate should be as small as possible while still protecting its invariants.

The Order aggregate should contain `OrderLine` entities because the invariant "maximum twenty lines" requires checking the entire collection. The Order aggregate should not contain the `Customer` entity because the Customer has its own lifecycle and its own invariants. If the Order needed to reference the Customer, it should reference only the `CustomerId` — a lightweight identifier that does not create an ownership relationship.

The practical test for aggregate boundaries is the invariant question: *which entities must be loaded together to enforce a business rule?* If the answer is "these two entities must be checked together," they belong in the same aggregate. If the answer is "these entities are independent," they belong in separate aggregates.

Overly large aggregates — those that contain too many entities — create performance and concurrency problems. When two users modify different parts of the same aggregate simultaneously, one of them receives a concurrency conflict. Smaller aggregates reduce contention and improve throughput.

The trade-off between aggregate size and invariant complexity requires careful analysis. An aggregate that is too small forces cross-aggregate coordination for business rules that span multiple entities, reintroducing the scattered invariant problem at a higher level. An aggregate that is too large serialises unrelated operations and degrades under concurrent load. The correct boundary is determined by the invariant question: which entities must be loaded together to enforce a business rule, and no more. In a .NET order system, the `Order` aggregate typically contains `OrderLine` entities because line count limits and total price calculation require the full collection. It does not contain `Invoice` or `Shipment` entities, because those belong to their own consistency boundaries with independent lifecycles. AI-generated code often incorrectly merges these into a single aggregate because the class diagram shows them connected — the engineer must override this tendency by enforcing the invariant-driven boundary rule at design time.

The design of aggregate boundaries has direct consequences for the repository implementation. In .NET with Entity Framework Core, each aggregate typically maps to a separate `DbContext` or a separate set of tables. The repository for an aggregate loads the root and its internal entities using `Include` or owned entity type configuration. The repository never loads partial aggregates — if an aggregate has three internal entities, the repository loads all three or none.

This all-or-nothing loading strategy may seem inefficient, but it is correct. Loading a partial aggregate and allowing modifications to it creates the risk that the loaded state does not reflect the complete aggregate, and the modifications will violate invariants that depend on entities that were not loaded. The performance cost of loading additional entities is substantially smaller than the consistency cost of a partial load.

---

## Repositories and Aggregate-Level Persistence

The repository pattern in DDD operates at the aggregate level. A repository loads an entire aggregate from the database and saves the entire aggregate back. It never persists individual entities within an aggregate independently.

This is not an implementation convenience — it is a consistency guarantee. When the repository saves an aggregate, it saves the complete state of the aggregate as it exists after the transaction. If the aggregate contained three order lines before the operation and two after, the repository persists two order lines. The aggregate is the unit of persistence, not the individual entity.

In .NET with Entity Framework Core, this means that the `DbContext` configuration for an aggregate should use owned entity types or explicit include statements to ensure that the entire aggregate is loaded as a single unit. The repository's `SaveAsync` method should call `Update` on the root entity and let EF Core's change tracker handle the cascade to owned entities. The `OrderLine` entities within the Order aggregate are typically configured as owned entity types using `OwnsMany(o => o.Lines)`, which ensures that EF Core treats them as part of the Order aggregate rather than as independent entities with their own table.

This configuration has a practical implication for database design: the Order and its OrderLines share a single table or a tightly coupled set of tables. Updates to OrderLines are part of the same database transaction as updates to the Order root. There is no possibility of a partial commit where the Order is saved but an OrderLine is not, because the entire aggregate is persisted as a single transactional unit.

The aggregate-level persistence pattern also determines how optimistic concurrency is implemented. In .NET with EF Core, the aggregate root carries a concurrency token — typically a `RowVersion` property. When two transactions modify the same aggregate concurrently, the second transaction detects the concurrency conflict at the root level and throws a `DbUpdateConcurrencyException`. This is correct behaviour: two concurrent modifications to the same aggregate represent a genuine business conflict that must be resolved, either by retrying the entire operation or by applying conflict resolution logic at the application level.

Aggregates in separate contexts or separate repositories can be modified concurrently without conflict, because they are independent consistency boundaries. This is a deliberate design choice — by keeping aggregates small, the team minimises concurrency contention and maximises throughput. The engineering discipline is to resist the temptation to merge aggregates that are frequently modified together: if two aggregates are always changed in the same transaction, they may belong in a single aggregate. But if they can be changed independently, keeping them separate preserves concurrency performance.

---

## Aggregates and Domain Events

Aggregates handle state changes within a boundary. When something meaningful happens — an order is placed, a line is added, a shipment is dispatched — that occurrence needs to be captured as a domain event. The aggregate root is the natural publisher of domain events, because it is the structural boundary where business decisions are made.

The connection between aggregates and domain events is that the aggregate produces events when invariants are satisfied, and those events propagate the business fact to other bounded contexts. The aggregate ensures consistency within its boundary; domain events propagate consistency across boundaries.

---

## Aggregates Define Where Invariants Live

The aggregate is the structural mechanism that prevents the scattered invariant problem. Business rules are enforced at the aggregate root, and the root is the only entry point for modifications. This eliminates the gaps that scattered validation creates and provides a single, reliable point of control for every business rule.

In .NET systems, the aggregate boundary is enforced through encapsulation: private collections, internal constructors, and public methods on the root that validate invariants before allowing changes. When an engineer — or an AI assistant — tries to modify aggregate state, they must go through the root, and the root ensures that the modification is valid.

The aggregate discipline is particularly important when AI generates application service code. AI will produce use cases that create, load, and modify aggregates. If the aggregate root enforces invariants correctly, the AI-generated application code only needs to call the appropriate methods on the root — the invariants are guaranteed by the root, not by the application code. This separation of concerns means that the application layer can be AI-generated with confidence, because the domain layer provides the structural guarantees.

The next question is how to capture the business facts that aggregates produce — how to record that something meaningful happened and propagate that fact to other parts of the system. That is the domain event.
