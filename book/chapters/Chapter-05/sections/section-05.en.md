# Section 05 — Domain Events

## The Coupled Notification Problem

A .NET team builds an order management system. When an order is placed, the `Order` aggregate calls three services directly: it reserves inventory, it charges the customer's payment method, and it sends a confirmation email. The three calls are sequential, synchronous, and embedded in the `Order` aggregate's `Place()` method.

A business requirement arrives: the accounting team needs to generate a tax invoice when an order is placed. The engineers add a fourth service call to the `Place()` method. A second requirement arrives: the marketing team needs a notification when a high-value order is placed. The engineers add a fifth service call. A third requirement: the analytics team needs to log order events for a recommendation engine. The engineers add a sixth.

Each addition makes the `Place()` method longer, slower, and more fragile. When the email service is down, the order placement fails — even though the business operation succeeded. When the analytics team changes their API, the order placement code must be modified. When the accounting team requests a change to the invoice format, the order placement code is affected.

The root cause is that the `Order` aggregate knows about every system that cares about order placement. Every new consumer creates a new dependency, and every dependency creates a new failure mode. The aggregate has become a coupling point that connects unrelated business concerns through direct method calls.

This coupling compounds over time in ways that are not immediately visible. Each service call added to the `Place()` method introduces its own timeout configuration, retry policy, and error-handling logic. The method grows from a simple business operation into a coordination orchestrator that manages network boundaries, serialization formats, and infrastructure idiosyncrasies. When the email service adopts a new SDK version, the order placement code must be updated. When the payment gateway changes its rate limits, the order placement code must absorb the retry logic. When the analytics team introduces a new required field, the order placement code must be extended to supply it.

The coupling also creates temporal dependencies. The order placement latency becomes the sum of all downstream call latencies. If inventory reservation takes 200 milliseconds, payment processing takes 500 milliseconds, email sending takes 300 milliseconds, invoice generation takes 250 milliseconds, and analytics logging takes 150 milliseconds, the `Place()` method blocks for 1.4 seconds — and the order cannot be confirmed until every downstream system responds. A single slow consumer degrades the experience for every order, even though the slow consumer's concern is entirely unrelated to the order placement business rule.

Over multiple release cycles, the aggregate accumulates implicit contracts with downstream systems. The `Order` class gains properties like `IsInvoiceGenerated` or `AnalyticsLogged` that exist solely to satisfy infrastructure concerns. The domain model becomes polluted with implementation details, and refactoring any single consumer requires understanding the full dependency graph embedded in the aggregate.

---

## What Domain Events Are

A domain event is a record of something meaningful that happened in the domain. It is not a UI event, a message broker notification, or an infrastructure callback. It is a business fact: "an order was placed," "a payment was received," "a shipment was dispatched."

To be precise, a domain event satisfies four criteria. First, it represents a state change that the business cares about — not every technical state change qualifies. A database row being updated is not a domain event; a customer's order transitioning from Pending to Placed is. Second, it is named in the past tense because it describes something that has already occurred, not something that should happen. Third, it is immutable: once created, the event's data never changes because the fact it records is irreversible. Fourth, it carries only the data that consumers need to react to the business fact — no instructions, no commands, no routing metadata beyond what the messaging infrastructure requires.

What a domain event is not matters as much as what it is. A domain event is not a command. Commands like `PlaceOrder` or `SendEmail` express intent and expect a response; events express outcome and expect nothing. A domain event is not an audit log entry, although it may feed one. Audit logs capture everything for compliance; domain events capture only what downstream business processes need to react to. A domain event is not an integration event — although the terms are sometimes used interchangeably, integration events are a narrower subset that crosses system boundaries, while domain events can also propagate within a single bounded context between aggregates.

Domain events decouple the producer of a business fact from its consumers. When an order is placed, the `Order` aggregate publishes an `OrderPlaced` event. The inventory system, the payment system, the email system, the accounting system, and the analytics system each subscribe to this event and react independently. The `Order` aggregate does not know — and must not know — which systems consume its events.

The domain event is an immutable record. It contains the data that consumers need to react to the business fact: the order ID, the customer ID, the order total, the timestamp. It does not contain commands or instructions — it is a statement of fact, not a request for action.

The naming convention for domain events is past tense: `OrderPlaced`, `PaymentReceived`, `ShipmentDispatched`. The past tense communicates that the event has already happened — it is a record, not a command. This distinction prevents the common mistake of treating domain events as synchronous commands that require an immediate response.

```mermaid id="diagram-05-06"
graph TD
    ORDER["Order Aggregate\n(Order Placed)"]
    ORDER -->|"publishes"| EVENT["OrderPlaced Event\n- OrderId\n- CustomerId\n- TotalAmount\n- Timestamp"]

    EVENT -->|"consumed by"| INV["Inventory Reservation\n(Reservation System)"]
    EVENT -->|"consumed by"| PAY["Payment Processing\n(Payment System)"]
    EVENT -->|"consumed by"| EMAIL["Email Notification\n(Notification System)"]
    EVENT -->|"consumed by"| ACCT["Tax Invoice Generation\n(Accounting System)"]
    EVENT -->|"consumed by"| ANALYTICS["Order Analytics\n(Analytics Platform)"]

    style ORDER fill:#1a3a1a,stroke:#4aff4a,color:#fff
    style EVENT fill:#2a2a1a,stroke:#ffff4a,color:#fff
    style INV fill:#1a1a3a,stroke:#4a4aff,color:#fff
    style PAY fill:#1a1a3a,stroke:#4a4aff,color:#fff
    style EMAIL fill:#1a1a3a,stroke:#4a4aff,color:#fff
    style ACCT fill:#1a1a3a,stroke:#4a4aff,color:#fff
    style ANALYTICS fill:#1a1a3a,stroke:#4a4aff,color:#fff
```

The diagram shows the `Order` aggregate publishing an `OrderPlaced` event that is consumed by five independent systems. The aggregate does not reference any of the consumers. Adding a new consumer — for example, a loyalty points system — requires no changes to the aggregate. The decoupling is structural: the aggregate publishes facts, and consumers subscribe to them.

---

## Domain Events in .NET

In .NET, domain events are typically implemented as immutable records with strongly-typed properties. The aggregate root publishes events through an event publisher interface, and consumers subscribe to events through a dispatcher or message broker.

```csharp id="code-05-05"
// Target Framework: .NET 9.0
// Chapter: 05 | Section: 05
// book/chapters/chapter-05/sections/section-05.en.md
//
// A domain event record, a publisher interface, and consumers in
// separate bounded contexts that reference only the event contract.

// Domain event record — immutable, past tense, business fact
public sealed record OrderPlacedEvent : IDomainEvent
{
    public required OrderId OrderId { get; init; }
    public required CustomerId CustomerId { get; init; }
    public required Money TotalAmount { get; init; }
    public required DateTimeOffset Timestamp { get; init; }
    public required IReadOnlyList<OrderItemSnapshot> Items { get; init; }
}

// Event publisher interface — domain layer port
public interface IDomainEventPublisher
{
    Task PublishAsync<TDomainEvent>(
        TDomainEvent domainEvent,
        CancellationToken cancellationToken = default)
        where TDomainEvent : notnull;
}

// Within the Order aggregate root — publish after invariant enforcement
public sealed class Order
{
    private readonly List<IDomainEvent> _domainEvents = new();

    public IReadOnlyList<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    public void Place()
    {
        // Invariants are checked here — order is valid
        if (_lines.Count == 0)
            throw new InvalidOperationException("Cannot place empty order");

        Status = OrderStatus.Placed;
        PlacedAt = DateTimeOffset.UtcNow;

        // Record the business fact — do not publish yet
        _domainEvents.Add(new OrderPlacedEvent
        {
            OrderId = Id,
            CustomerId = CustomerId,
            TotalAmount = CalculateTotal(),
            Timestamp = PlacedAt,
            Items = _lines.Select(l => new OrderItemSnapshot
            {
                ProductId = l.ProductId,
                Quantity = l.Quantity,
                UnitPrice = l.UnitPrice
            }).ToList()
        });
    }
}

// Consumer in the Invoicing bounded context
namespace Invoicing.EventHandlers;

public sealed class OrderPlacedEventHandler
{
    private readonly IInvoiceGenerator _generator;

    public OrderPlacedEventHandler(IInvoiceGenerator generator)
        => _generator = generator;

    public async Task HandleAsync(
        OrderPlacedEvent domainEvent,
        CancellationToken cancellationToken)
    {
        var invoice = await _generator.GenerateForOrder(
            domainEvent.OrderId,
            domainEvent.Items,
            domainEvent.TotalAmount,
            cancellationToken);
    }
}

// Consumer in the Notification bounded context
namespace Notifications.EventHandlers;

public sealed class OrderPlacedEventHandler
{
    private readonly IEmailService _emailService;

    public OrderPlacedEventHandler(IEmailService emailService)
        => _emailService = emailService;

    public async Task HandleAsync(
        OrderPlacedEvent domainEvent,
        CancellationToken cancellationToken)
    {
        await _emailService.SendOrderConfirmation(
            domainEvent.CustomerId,
            domainEvent.OrderId,
            cancellationToken);
    }
}
```

The event is a simple immutable record with strongly-typed properties. The aggregate records the event during `Place()` but does not publish it immediately — the publishing happens after the repository saves the aggregate, ensuring that the event is only dispatched if the transaction succeeds. The consumers in the Invoicing and Notification contexts reference only the event contract, not the `Order` model itself.

---

## AI-Generated Event Systems: Common Mistakes

AI-generated event systems often conflate domain events with infrastructure events or UI events. The three most common mistakes are:

**Too fine-grained:** Every property change produces an event. An `OrderLineQuantityChanged` event, an `OrderLinePriceChanged` event, an `OrderShippingAddressUpdated` event. The result is an event storm where consumers cannot distinguish meaningful business facts from noise.

**Too coarse-grained:** A single `SystemEvent` class carrying a JSON payload. Every business occurrence is recorded as the same event type with a string payload. The result is events that carry no type safety and no semantic meaning — consumers must deserialize and inspect the payload to determine what happened.

**Infrastructure coupling:** The aggregate publishes events through a concrete message broker class rather than through a domain interface. The aggregate depends on RabbitMQ or Azure Service Bus, and changing the broker requires modifying the domain layer.

The correct granularity is determined by the business question: *what occurrence would a consumer need to react to?* If the accounting system needs to know when an order is placed (not when each line is added, not when the address changes), the event is `OrderPlaced`. If the shipping system needs to know when a specific line item is dispatched, the event is `LineItemShipped`. The event granularity follows the consumer's needs, not the data model's structure.

When guiding AI to generate event systems, the engineer must provide constraints that anchor the generation to domain semantics rather than data structure. The most effective approach is to supply the domain model definitions, a list of business processes that react to state changes, and explicit rules: events must be past-typed, immutable records; events must carry only the data consumers require; events must not reference infrastructure types. Without these constraints, AI models tend to produce events that mirror database table structures — one event per entity, with every column as a property — which reproduces the coupling problem in event form.

A practical technique is to ask the AI to enumerate the business processes that depend on each aggregate, then generate one event per process triggering point rather than one event per state mutation. For example, the Order aggregate may participate in five business processes: inventory reservation, payment processing, confirmation notification, tax invoice generation, and analytics tracking. These five processes map to three distinct events — `OrderPlaced`, `OrderPaymentConfirmed`, and `OrderCancelled` — not five, because some processes share the same triggering fact. The engineer validates this mapping against the domain expert's mental model, not against the class diagram.

Another frequent AI-generated mistake is publishing domain events from within infrastructure adapters rather than from aggregate roots. A generated `OrderService` might call `_eventPublisher.PublishAsync(new OrderPlacedEvent(...))` directly inside a controller action or a background job, bypassing the aggregate's invariant enforcement entirely. The event fires before the aggregate has validated its state, meaning consumers may react to business facts that were never actually confirmed. The correct placement is inside the aggregate root's method — after invariants pass but before the repository persists — with the dispatcher invoked only after a successful transaction commit. Engineers must audit every `PublishAsync` call site in generated code to verify that the event originates from within an aggregate boundary and that the publishing occurs at the correct lifecycle stage. This audit cannot be automated by structural tests alone; it requires an understanding of the aggregate's state machine that only the domain model specification provides.

AI models also tend to include infrastructure metadata in event payloads — correlation IDs, trace identifiers, routing keys, and broker-specific headers — inside the domain event record itself. These fields belong in the messaging infrastructure layer, not in the domain contract. Including them couples every consumer to the producer's infrastructure choices. If the team later migrates from RabbitMQ to Azure Service Bus, every consumer that deserialises the event's `RoutingKey` property must be updated. The domain event record should contain only business data: IDs, amounts, timestamps, and entity snapshots. All transport metadata belongs in a separate envelope type managed by the messaging infrastructure, never by the domain layer.

---

## Event Publishing and Transactional Integrity

The relationship between domain events and transactional integrity is critical. The aggregate records events during state changes, but the events should be published only after the transaction commits. If the aggregate publishes an event before the transaction commits, and the transaction fails, consumers have received a fact that never happened.

In .NET, the typical pattern is:

1. The aggregate records domain events in a collection during business operations.
2. The repository saves the aggregate and its events in the same transaction.
3. After the transaction commits, a dispatcher publishes the events to consumers.

This pattern ensures that events are only published for committed transactions. The in-memory event collection on the aggregate root serves as a staging area: events are recorded when the business operation happens, but they are not visible to the outside world until the persistence transaction succeeds.

However, this pattern has a limitation when the message broker is a separate system from the database. If the transaction commits successfully but the dispatcher crashes before publishing the events, the events are lost. The aggregate state has changed, but no consumer has been notified. This is the dual-write problem: the system writes to two independent stores (database and message broker) without atomicity guarantees between them.

The outbox pattern solves this reliability gap. Instead of publishing events directly to the message broker after the transaction commits, the repository writes the events to an `Outbox` table within the same transaction as the aggregate. A separate background process — the outbox relay — polls the `Outbox` table, publishes each event to the message broker, and marks it as dispatched. Because the event write and the aggregate write share a transaction, either both succeed or both fail. The relay guarantees at-least-once delivery: if the relay crashes after publishing but before marking an event as dispatched, the event is published again on relay restart. Consumers must therefore be idempotent — they must handle duplicate deliveries without side effects.

In .NET, the outbox pattern integrates cleanly with the repository lifecycle. The repository saves the aggregate, writes its domain events to the outbox table, and the transaction commits atomically. The outbox relay runs as a hosted service using `IHostedService` or a background worker, processing the outbox table with configurable polling intervals. This architecture keeps the domain layer free of infrastructure concerns while guaranteeing that every committed business fact eventually reaches its consumers.

---

## Events Across Bounded Contexts

Domain events are the primary mechanism for cross-context communication. When the Sales context publishes an `OrderPlaced` event, the Invoicing context consumes it and generates a tax invoice, the Notification context consumes it and sends a confirmation email, and the Analytics context consumes it and records the event for the recommendation engine.

Each consumer transforms the event into its own context-specific action. The Invoicing context creates an `Invoice` in its own model. The Notification context creates an `EmailMessage` in its own model. The Analytics context creates an `OrderRecord` in its own model. The event provides the shared contract; each consumer provides the context-specific interpretation.

This decoupling has a practical implication: adding a new consumer to the `OrderPlaced` event requires no changes to the Sales context. The Sales team does not need to know about the loyalty points system, the fraud detection system, or any other system that reacts to order placement. The event is an open contract: anyone can subscribe, and subscribing does not create a dependency on the producer.

This openness introduces a versioning challenge. As the system evolves, the event contract must change: new fields are added, deprecated fields are removed, and the semantic meaning of existing fields may shift. Every producer change has the potential to break existing consumers, even though the consumers live in separate deployment units and may be maintained by different teams.

The most reliable versioning strategy is backward-compatible extension. New fields are always added as optional with sensible defaults. Existing fields are never removed or renamed in a breaking way — instead, a new field is introduced alongside the old one, consumers are migrated, and the old field is deprecated in a subsequent release. This approach requires discipline: the producer must never remove a field that existing consumers depend on without first confirming that all consumers have migrated.

For breaking changes that cannot be accommodated through extension, the producer publishes both the old and new event versions simultaneously during a transition period. Consumers on the old version continue to function while they are updated to consume the new version. The transition period is bounded — the producer sets a deprecation date after which the old version is no longer published. This strategy mirrors the API versioning practices used in HTTP services, but applied to asynchronous event contracts. Each versioned event type is a distinct record, such as `OrderPlacedV1` and `OrderPlacedV2`, and the relay routes each to the correct consumer group.

---

## Domain Events Connect Aggregates to the System

Domain events are the mechanism that propagates business facts from one aggregate to other parts of the system. The aggregate ensures consistency within its boundary; domain events propagate that consistency across boundaries.

The next question is how to extract domain knowledge systematically and how AI assistance can support domain modelling without undermining the disciplines that make domain events, aggregates, and bounded contexts effective.
