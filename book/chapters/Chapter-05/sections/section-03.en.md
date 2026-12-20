# Section 03 — Bounded Contexts and Context Mapping

## The God Model Problem

A .NET team builds an order management system. The product owner describes three business processes: the sales team creates orders, the fulfillment team ships orders, and the accounting team invoices orders. The engineers build a single `Order` class with forty properties, fifteen methods, and side effects that cascade across unrelated business processes. The sales team's concept of "order" (customer details, pricing, discounts) lives in the same class as the fulfillment team's concept of "order" (shipping address, carrier selection, tracking numbers) and the accounting team's concept of "order" (tax liability, payment status, credit notes).

The result is a class that no team owns. The sales team adds a property, which breaks a fulfillment workflow. The accounting team adds a method, which changes the behaviour of a sales query. Every change requires coordinating with every team that uses the class, and every team that uses the class has different priorities, different timelines, and different definitions of what "correct" means.

This is not a design failure. It is the predictable consequence of modelling the domain as a single, unified space. In reality, the same word "order" means fundamentally different things to different teams, and those meanings must not share a single class. The boundary that separates them is called a bounded context.

The God model problem is especially prevalent in .NET systems that use a shared database schema. When all teams read from and write to the same tables, the natural tendency is to build a single entity class that maps to those tables. The `Order` class gains forty properties because the database table has forty columns — one set from Sales, another from Fulfillment, a third from Invoicing. The class becomes a mirror of the database schema rather than a representation of a business concept. Entity Framework Core encourages this pattern by default: a single `DbContext` with entity configurations that map all tables to classes in a single namespace. Breaking out of this pattern requires deliberate architectural choices — separate contexts, separate projects, explicit boundary definitions — that the framework does not enforce automatically.

---

## What Bounded Contexts Are

A bounded context is the explicit boundary within which a particular domain model is valid. Inside the boundary, every term, every entity, every value object, and every operation has a single, unambiguous meaning. Outside the boundary, the same term may mean something entirely different, and the models must not leak across the boundary.

The bounded context is not a technical artefact like a namespace or a project reference. It is a business-level decision: which team is responsible for which concepts, and where does one team's model end and another's begin? The technical implementation follows this decision — separate namespaces, separate projects, separate databases — but the decision itself is organizational.

The bounded context concept builds directly on strategic design from Section 01 and the ubiquitous language from Section 02. Strategic design identifies which subdomains are important. The ubiquitous language defines what exists within each subdomain. The bounded context defines the structural boundary that prevents models from one subdomain from leaking into another. Without all three disciplines working together, the system drifts toward the undifferentiated codebase.

In an order management system, the three bounded contexts might be Sales, Fulfillment, and Invoicing. Each has its own `Order` model. The Sales `Order` contains customer details, product selections, and pricing. The Fulfillment `Order` contains shipping details, carrier assignments, and tracking information. The Invoicing `Order` contains tax calculations, payment obligations, and credit notes. These are three different classes with the same name that serve three different teams with three different purposes.

The engineering discipline is to prevent these models from leaking. The Sales `Order` must not be imported by Fulfillment code. The Fulfillment `Order` must not appear in Invoicing logic. Each context operates on its own model, and translation between contexts is an explicit, controlled process — not an implicit side effect of shared code.

```mermaid id="diagram-05-04"
graph LR
    subgraph SALES ["Sales Context"]
        SO["Order\n(customer, pricing,\ndiscounts)"]
    end

    subgraph FULFILLMENT ["Fulfillment Context"]
        FO["Order\n(shipping, carrier,\ntracking)"]
    end

    subgraph INVOICING ["Invoicing Context"]
        IO["Order\n(tax, payment,\ncredit notes)"]
    end

    SO -->|"Upstream: Sales\nprovides pricing data"| FO
    FO -->|"Upstream: Fulfillment\nprovides shipping confirmation"| IO
    IO -->|"Downstream: Invoicing\nconsumes from both"| SO

    SO -.->|"ACL: translate\nSales Order →\nFulfillment Order"| FO
    FO -.->|"ACL: translate\nFulfillment Order →\nInvoicing Order"| IO

    style SALES fill:#1a3a1a,stroke:#4aff4a,color:#fff
    style FULFILLMENT fill:#1a1a3a,stroke:#4a4aff,color:#fff
    style INVOICING fill:#3a1a3a,stroke:#ff4aff,color:#fff
```

The diagram shows three bounded contexts, each with its own Order model, connected by explicit translation boundaries. The arrows indicate upstream/downstream relationships: Sales provides data that Fulfillment consumes, and Fulfillment provides data that Invoicing consumes. The dashed ACL lines indicate translation layers that convert one model into another at the context boundary.

---

## Context Mapping: How Contexts Relate

Context mapping is the practice of documenting how bounded contexts relate to each other. A context map records which contexts are upstream (providers of data or services), which are downstream (consumers of data or services), and what integration pattern they use.

The most common integration patterns are:

**Shared Kernel:** Two contexts share a small set of common models that both teams maintain. This is useful when two contexts have genuinely overlapping concepts but is risky because changes to the shared kernel affect both teams simultaneously.

**Customer-Supplier:** One context (the supplier) provides services to another (the customer). The customer's needs influence the supplier's API, but the supplier is not blocked by the customer's timeline. In .NET, this typically manifests as one project exposing an interface that another project consumes.

**Anti-Corruption Layer:** A translation boundary that converts one context's model into another's, preventing the downstream context from being corrupted by the upstream context's model. This is the most common pattern in enterprise .NET systems because it provides the strongest isolation.

**Open Host Service:** The upstream context exposes a well-defined protocol that multiple downstream contexts can consume. This is typical for platform APIs where the provider does not want to customise its interface for each consumer.

The choice of integration pattern is an architectural decision that directly affects code structure. An anti-corruption layer requires a translation class in the downstream context. A shared kernel requires a shared project referenced by both contexts. A customer-supplier relationship requires interface definitions that the supplier controls. These are not implementation details — they are structural decisions that determine how the system evolves and how teams coordinate their work.

The selection of an integration pattern should be documented in the context map with a rationale — not just the pattern chosen but why it was chosen over alternatives. When a new engineer encounters an anti-corruption layer between Sales and Fulfillment, the context map should explain whether the ACL exists because the two contexts have divergent models, because the Sales team refuses to accommodate Fulfillment's data requirements, or because the two contexts have different change cadences that make direct coupling risky. Without the rationale, the next engineer may "simplify" the system by removing the ACL and introducing a coupling that will cause problems six months later.

In .NET, context map patterns also affect NuGet package boundaries. A shared kernel typically lives in a shared package that both contexts reference. An anti-corruption layer lives in the downstream context's project. An open host service lives in the upstream context's package and is consumed by multiple downstream packages. The package dependency graph should mirror the context map — when it does not, the map is outdated or the packages are misorganised.

In practice, most enterprise .NET systems use anti-corruption layers as the default integration pattern because they provide the strongest isolation. The translation cost is real — someone must write and maintain the adapter code — but the benefit is that each context can evolve independently. The Sales team can restructure its Order model without affecting Fulfillment code, as long as the adapter is updated to handle the new structure. This independence is the primary engineering value of bounded contexts.

```csharp id="code-05-03"
// Target Framework: .NET 9.0
// Chapter: 05 | Section: 03
// book/chapters/chapter-05/sections/section-03.en.md
//
// Three Order classes in separate bounded contexts, each with properties
// and methods specific to its context. An ACL translates between them.

// Context: Sales
namespace Sales.Orders;

public sealed class Order
{
    public OrderId Id { get; }
    public CustomerId CustomerId { get; }
    public IReadOnlyList<OrderLine> Lines { get; }
    public Money TotalPrice { get; }
    public DiscountPercentage Discount { get; }

    public Money CalculateFinalPrice()
    {
        var subtotal = Lines.Sum(l => l.LineTotal);
        var discountAmount = subtotal.Apply(Discount);
        return subtotal - discountAmount;
    }
}

// Context: Fulfillment
namespace Fulfillment.Orders;

public sealed class Order
{
    public OrderId Id { get; }
    public SalesOrderId SourceOrderId { get; }
    public ShippingAddress Address { get; }
    public Carrier Carrier { get; }
    public TrackingNumber TrackingNumber { get; }
    public ShipmentStatus Status { get; }

    public void AssignCarrier(Carrier carrier)
    {
        if (Status != ShipmentStatus.Pending)
            throw new InvalidOperationException(
                "Cannot reassign carrier after shipment");
        Carrier = carrier;
    }
}

// Context: Invoicing
namespace Invoicing.Orders;

public sealed class Order
{
    public OrderId Id { get; }
    public SalesOrderId SourceOrderId { get; }
    public Money TaxLiability { get; }
    public PaymentStatus PaymentStatus { get; }
    public IReadOnlyList<CreditNote> CreditNotes { get; }

    public void ApplyCreditNote(CreditNote note)
    {
        CreditNotes.Add(note);
        PaymentStatus = PaymentStatus.Credited;
    }
}

// Anti-Corruption Layer: translates Sales Order → Fulfillment Order
namespace Fulfillment.ACL;

public sealed class SalesToFulfillmentAdapter
{
    private readonly ISalesOrderRepository _salesOrders;

    public SalesToFulfillmentAdapter(ISalesOrderRepository salesOrders)
        => _salesOrders = salesOrders;

    public FulfillmentOrder Convert(SalesOrderId salesOrderId)
    {
        var salesOrder = _salesOrders.GetById(salesOrderId);
        return new FulfillmentOrder
        {
            SourceOrderId = salesOrderId,
            Address = MapAddress(salesOrder.ShippingAddress),
            Status = ShipmentStatus.Pending
        };
    }

    private ShippingAddress MapAddress(SalesAddress source)
        => new(source.Street, source.City, source.PostalCode);
}
```

The code shows three classes named `Order` in three namespaces, each containing only the properties and methods relevant to its bounded context. The Sales `Order` knows about pricing and discounts. The Fulfillment `Order` knows about shipping and carriers. The Invoicing `Order` knows about tax and payments. No class leaks context-specific knowledge into another context.

The `SalesToFulfillmentAdapter` is the anti-corruption layer. It translates the Sales model into the Fulfillment model at the context boundary, preventing Fulfillment code from depending on Sales internals. If the Sales team changes the `Order` structure, only the adapter needs to be updated — the Fulfillment context is insulated.

---

## The AI Amplification of God Models

AI-generated code makes the God model problem worse. Given a large, complex class with many methods, AI generates code that calls methods on it without questioning whether those methods belong together. The AI sees a class with `CalculatePrice()`, `ShipOrder()`, and `GenerateInvoice()` and generates code that invokes all three, because from the AI's perspective, they are all methods on the same object.

The result is code that tightens the coupling between contexts. Every new method added to the God model becomes available to every consumer, and AI assistance makes those consumers more numerous and more tightly coupled than they would be with manual coding alone.

The bounded context discipline counters this tendency. When each context has its own model, AI-generated code within a context operates only on that context's model. The Sales AI assistant cannot accidentally call `ShipOrder()` because that method does not exist in the Sales model. The boundary is enforced by the code structure, not by the engineer's memory.

---

## Where to Draw the Boundaries

The question of where to draw bounded context boundaries is a business decision, not a technical one. The boundaries follow organisational lines: which team is responsible for which concepts? The Sales team owns customer relationships and pricing. The Fulfillment team owns shipping and logistics. The Invoicing team owns financial transactions.

In .NET systems, these organisational boundaries typically map to project boundaries. Each bounded context becomes a separate project (or set of projects) with its own namespace, its own models, and its own tests. The projects reference each other only through well-defined interfaces, and anti-corruption layers handle translation at the boundaries.

The practical indicator that a boundary is wrong is the frequency of cross-context changes. If a single business operation requires changes in multiple bounded contexts, the boundary may be in the wrong place. The team should evaluate whether the two contexts should be merged (if they share the same team and the same change cadence) or whether the boundary should be adjusted (if the business concepts are more tightly coupled than the current model suggests).

The temptation in .NET projects is to draw boundaries along technical lines — a data access context, a business logic context, a presentation context. This is layering, not bounded context separation, and it does not solve the semantic coupling problem. The Fulfillment team's data access code and the Sales team's data access code may share the same ORM, but they operate on different models with different invariants. Bounded contexts must follow business concepts, not technical layers.

---

## Context Maps as Living Documents

The context map is not a one-time architectural artefact. It is a living document that must be updated as contexts evolve, teams reorganise, and integration patterns change. An outdated context map is worse than no context map at all, because it gives engineers false confidence about relationships that no longer exist.

When a new team takes ownership of a context, the upstream/downstream relationships may change. When a business process is reorganised, the boundaries may shift. When a new integration pattern is adopted — for example, migrating from point-to-point integration to an event-driven architecture — the context map must reflect the new reality.

In .NET specifically, context maps are often maintained as architectural decision records (ADRs) or as diagrams in the team's documentation repository. The map should be reviewed during architecture retrospectives and updated whenever a boundary changes. The cost of an outdated context map is subtle but real: new engineers make integration decisions based on relationships that no longer exist, and the resulting code violates assumptions that the rest of the system depends on.

---

## Bounded Contexts Connect Language to Structure

The bounded context is the structural mechanism that enforces the ubiquitous language. Without bounded contexts, the language has no boundaries — the same term can drift to mean different things in different parts of the codebase, and no structural constraint prevents the drift. The term "order" in Sales and the term "order" in Fulfillment become gradually more different as each team modifies its model, and without a bounded context boundary, nothing prevents those modifications from leaking across teams.

With bounded contexts, each context maintains its own vocabulary, and the boundaries prevent vocabulary from one context polluting another. The bounded context is the structural enforcement mechanism for the linguistic discipline established in Section 02.

The next question is how to maintain consistency within a bounded context: how to group entities and value objects into transactional units that preserve invariants. That is the aggregate.
