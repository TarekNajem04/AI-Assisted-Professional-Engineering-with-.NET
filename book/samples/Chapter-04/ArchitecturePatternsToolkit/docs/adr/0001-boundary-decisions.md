# ADR 0001 — Boundary Decisions for the Orders Sample

- Status: Accepted
- Date: 2026-12-09
- Sample: `book/samples/Chapter-04/ArchitecturePatternsToolkit`
- Chapter: 04 — Modern .NET Architecture Fundamentals (Section 06)

## Context

Chapter 04 argues that architectural boundaries are enforceable contracts, but it also acknowledges a gray zone: some decisions do not follow automatically from layering, Clean Architecture, or dependency injection. This ADR records the gray-zone decisions for the sample so that future changes have an explicit policy instead of an implicit convention.

The decisions below cover four recurring questions:

1. Where do request and response DTOs live?
2. What belongs in a shared kernel, and does this sample need one?
3. How does the domain talk to an external inventory system?
4. What shape do domain events take when they cross an application port?

## Decision 1 — DTO ownership

**Application owns the HTTP-facing contracts.**

`PlaceOrderRequest`, `OrderItemRequest`, and `OrderStatusResponse` live in `ArchitecturePatternsToolkit.Application/Features/Orders/Contracts`. The API project maps JSON to those types directly; it does not define a second set of transport DTOs and it never returns Domain entities.

Consequences:

- The API stays a thin composition and translation layer.
- Domain entities can evolve without silently changing the HTTP contract.
- A future non-HTTP adapter can reuse the same application contracts.

Review trigger: if a transport needs a representation that is materially different from the application contract (for example, HAL links or gRPC protobufs), add a transport-specific DTO in the adapter rather than polluting the application contract.

## Decision 2 — Shared kernel policy

**No shared-kernel project is introduced for this sample.**

The sample has one bounded context and one feature slice. Cross-cutting primitives that are genuinely domain-wide (`Money`, `OrderStatus`, `DomainException`) stay in the Domain project. Infrastructure-only helpers stay in Infrastructure. Application-only coordination types stay in Application.

Consequences:

- There is no project whose ownership is ambiguous.
- A helper is placed by its dependency direction, not by convenience.
- If a second bounded context appears, shared code must be promoted deliberately via a new ADR; it must not be copied into a "Shared" folder by default.

Review trigger: a second module needs a type that already exists in another module, or two modules begin to change the same type for different reasons.

## Decision 3 — Inventory anti-corruption adapter

**The Domain owns the `IInventoryService` port; Infrastructure owns the adapter.**

The Domain expresses only what the order workflow needs: check availability, reserve, and release. The in-memory adapter (`InMemoryInventoryService`) is an anti-corruption layer: it does not expose a third-party inventory model, reservation identifiers, or warehouse-specific concepts to the Domain or Application.

Consequences:

- The application use case is testable with a mock port.
- Replacing the adapter with a real inventory service does not change the Domain or Application projects.
- The adapter is responsible for translating transport failures and concurrency conflicts into application-level failures.

Review trigger: the inventory provider requires a concept the current port cannot express (for example, partial reservations or reservation expiry). Extend the port deliberately and update both adapters and tests.

## Decision 4 — Domain-event payloads

**Domain events are immutable records published through an Application port.**

`OrderPlacedEvent` is a Domain record. `IEventPublisher` is an Application port. `InMemoryEventPublisher` is an Infrastructure adapter. The use case publishes after the unit of work commits; the publisher does not participate in the database transaction.

Consequences:

- Event consumers do not depend on Infrastructure.
- Payloads are explicit and serializable by shape.
- Delivery is at-most-once in the sample; a production system needs an outbox or another durable dispatch mechanism.

Review trigger: a consumer needs guaranteed delivery, ordering, or schema versioning. Those are infrastructure decisions, not reasons to move the event into Infrastructure.

## Decision 5 — Persistence profile selection

**In-memory is the default; EF Core is an opt-in adapter.**

`Persistence:Provider` selects `InMemory` (default) or `SqlServer`. The in-memory adapter is deterministic and requires no external service, so tests and first-run verification are reproducible. The EF Core adapter maps order lines and the `Money` value object and is covered by an EF Core in-memory round-trip test.

Consequences:

- A reader can clone the repository and run the sample without provisioning SQL Server.
- The SqlServer profile fails fast when its connection string is missing.
- The sample uses `EnsureCreated` for the opt-in profile; production use requires migrations.

Review trigger: the EF adapter becomes the default, or a schema change is needed. Add migrations and a deployment step before changing the default.

## What this ADR does not decide

- Authentication and authorization.
- Distributed transactions or outbox delivery.
- API versioning and public compatibility policy.
- Multi-module or multi-tenant boundaries.

Those decisions are out of scope for this sample. If the sample grows into them, record a new ADR rather than extending this one silently.
