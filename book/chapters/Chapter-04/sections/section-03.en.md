# Section 03 — Clean Architecture, Hexagonal Architecture, and the Dependency Rule

## The Dependency Rule Is the Architecture

Architectural patterns fail not at the moment of adoption but at the moment of violation. A team adopts Clean Architecture, diagrams the concentric circles on a whiteboard, creates four projects in the solution — and six months later the domain entity carries a `[Key]` attribute, a `[Column]` annotation, and a `using` directive for `System.Text.Json`. The architecture has not been abandoned. It has been eroded, one convenience at a time, until the domain layer is as coupled to infrastructure as a flat monolith would be. The dependency rule — source code dependencies must point inward toward higher-level policies, never outward toward lower-level details — is the single constraint that determines whether an architecture is structural or decorative. When the rule holds, the system is testable, replaceable, and evolvable. When the rule is violated, the system is a layered monolith with extra projects.

The erosion described above is rarely intentional and almost never caught in code review, because each individual violation looks harmless in isolation. A developer adds `[Required]` to "save time writing a null check." Another adds `[JsonIgnore]` to keep a computed property out of an API response. Individually these edits are trivial; cumulatively they transfer ownership of the domain's shape from the business to whatever framework happens to be installed. The same mechanism explains why architecture diagrams age so badly: the diagram shows intent, while the compiler enforces nothing. In .NET, the practical defense is not discipline but structure — the next sections demonstrate how project references, interface ownership, and value objects turn the dependency rule from a slogan into a compile-time constraint.

## The Framework: Two Vocabularies, One Principle

Clean Architecture and Hexagonal Architecture are structural isomorphs. They express the same dependency-inversion principle in different vocabularies, and understanding both prevents lock-in to a single naming convention.

Clean Architecture, formalized by Robert C. Martin, organizes the system into concentric rings: Domain (entities, value objects, business invariants) at the center, Application (use cases, orchestration) around it, Infrastructure (persistence, messaging, external services) around that, and Presentation (controllers, API endpoints) at the periphery. Dependency arrows point inward. The Presentation layer depends on the Application layer. The Application layer depends on the Domain layer. The Infrastructure layer implements interfaces defined in the Domain layer. No layer depends on a layer outside it.

Hexagonal Architecture, formalized by Alistair Cockburn, organizes the system into a core (the application and domain) surrounded by ports and adapters. A port is a contract defined by the core: an interface that declares what the core needs from the outside world. An adapter is the concrete implementation of that contract by an infrastructure component. Inbound ports receive commands from the outside; outbound ports invoke services on the outside. The dependency arrow points inward: adapters depend on port interfaces defined by the core, never the reverse.

The structural equivalence is exact. Clean Architecture's concentric circles map to Hexagonal's core-and-periphery. Clean Architecture's interfaces map to Hexagonal's ports. Clean Architecture's implementations map to Hexagonal's adapters. The difference is vocabulary, not geometry.

```mermaid id="diagram-04-04"
flowchart LR
    subgraph CLEAN ["Clean Architecture — Concentric Rings"]
        direction TB
        C_P["Presentation<br/>Controllers · Minimal APIs"]
        C_A["Application<br/>Use Cases · DTOs"]
        C_D["Domain<br/>Entities · Value Objects · Invariants"]
        C_I["Infrastructure<br/>EF Core · HttpClient · Messaging"]

        C_P -->|"depends on"| C_A
        C_A -->|"depends on"| C_D
        C_I -->|"implements interfaces from"| C_D
    end

    subgraph HEX ["Hexagonal Architecture — Ports & Adapters"]
        direction TB
        H_A1["Adapter<br/>EF Core Repository"]
        H_A2["Adapter<br/>REST API Client"]
        H_A3["Adapter<br/>RabbitMQ Publisher"]
        H_Core["Core<br/>Domain + Application"]
        H_A4["Adapter<br/>Minimal API Controller"]
        H_A5["Adapter<br/>CLI Interface"]

        H_A1 -->|"implements outbound port"| H_Core
        H_A2 -->|"implements outbound port"| H_Core
        H_A3 -->|"implements outbound port"| H_Core
        H_Core -->|"defines inbound port"| H_A4
        H_Core -->|"defines inbound port"| H_A5
    end

    style CLEAN fill:#0a1628,stroke:#4a9eff,color:#fff
    style HEX fill:#0a2818,stroke:#4affaa,color:#fff
    style C_P fill:#1a1a3a,stroke:#4a4aff,color:#fff
    style C_A fill:#1a3a3a,stroke:#4affff,color:#fff
    style C_D fill:#3a1a3a,stroke:#ff4aff,color:#fff
    style C_I fill:#3a3a1a,stroke:#ffaa4a,color:#fff
    style H_Core fill:#3a1a3a,stroke:#ff4aff,color:#fff
    style H_A1 fill:#1a3a3a,stroke:#4affff,color:#fff
    style H_A2 fill:#1a3a3a,stroke:#4affff,color:#fff
    style H_A3 fill:#1a3a3a,stroke:#4affff,color:#fff
    style H_A4 fill:#1a1a3a,stroke:#4a4aff,color:#fff
    style H_A5 fill:#1a1a3a,stroke:#4a4aff,color:#fff
```

The diagram presents both models side by side. On the left, Clean Architecture's four concentric rings with inward-pointing dependency arrows. On the right, Hexagonal Architecture's core surrounded by adapter classes, each implementing a port interface defined by the core. The dark backgrounds distinguish the two vocabularies: navy for Clean Architecture's rings, green for Hexagonal's adapter boundary. The structural constraint is identical in both: the domain (the purple ring in Clean Architecture, the purple core in Hexagonal) depends on nothing outside itself. Every other component depends on the domain's abstractions, not the reverse.

In .NET practice, the two vocabularies are often combined. Clean Architecture's concentric circles provide the project structure — four class libraries, each referencing only inner projects. Hexagonal's port-adapter vocabulary provides the interface design guidelines — small, focused interfaces that declare what the domain needs, with concrete implementations wired via dependency injection. The combination produces an architecture that is both structurally clear and semantically precise.

## C# A/B Code: Framework-Coupled vs Framework-Free Domain

The dependency rule is tested at the domain entity. If the entity carries any framework annotation, any infrastructure reference, any serialization dependency, the rule is broken — regardless of how clean the rest of the architecture appears.

```csharp id="code-04-04"
// Target Framework: .NET 9.0
// Chapter: 04 | Section: 03
//
// ── Approach A: Naive — Domain Entity with Framework Dependencies ──────
//
// Anti-pattern: the domain entity knows about EF Core, serialization,
// and ASP.NET Core. This entity CANNOT be tested without a database
// context, and changing the persistence technology requires modifying
// the domain layer — the exact violation the Dependency Rule exists to
// prevent.

using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace ArchitecturePatternsToolkit.Domain.Entities;

public class Order
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int Id { get; set; }

    [Required]
    [Column(TypeName = "nvarchar(100)")]
    public string CustomerName { get; set; } = string.Empty;

    [Column(TypeName = "decimal(18,2)")]
    public decimal TotalAmount { get; set; }

    [JsonIgnore]
    public DateTime CreatedAt { get; set; }

    public OrderStatus Status { get; set; }
}

// ── Failure points ────────────────────────────────────────────────────
// 1. [Key], [Column] — EF Core annotations in the domain. Changing
//    the ORM requires modifying this entity.
// 2. [JsonIgnore] — serialization behavior in the domain. Changing
//    the API format requires modifying this entity.
// 3. string CustomerName — no value object. The domain cannot enforce
//    that a customer name is non-empty, trimmed, or length-bounded
//    without scattering validation across every code path.
// 4. decimal TotalAmount — raw primitive. Currency consistency cannot
//    be enforced at the type level; two Money values with different
//    currencies can be added without error.
// 5. No behavior — the entity is a data bag. Business rules live in
//    services, repositories, or controllers, not in the entity itself.

// ═══════════════════════════════════════════════════════════════════════════
//
// ── Approach B: Clean — Domain Entity with Zero Framework Dependencies ─
//
// Correct pattern: the entity has no using directives for any framework.
// No EF Core, no ASP.NET Core, no serialization library. Business rules
// are expressed as methods on the entity itself. Value objects enforce
// invariants at the type level. The persistence mechanism, transport
// mechanism, and serialization mechanism are absent. This entity can be
// tested by calling Order.Create(...) and verifying the result — no
// database, no HTTP pipeline, no mocking framework required.

namespace ArchitecturePatternsToolkit.Domain.Entities;

public sealed class Order
{
    private readonly List<OrderItem> _items = [];

    public Guid Id { get; private set; }
    public Guid CustomerId { get; private set; }
    public OrderStatus Status { get; private set; }
    public Money TotalAmount { get; private set; }
    public IReadOnlyList<OrderItem> Items => _items.AsReadOnly();

    public static Order Create(Guid customerId, IReadOnlyList<OrderItem> items)
    {
        if (customerId == Guid.Empty)
            throw new DomainException("Customer ID is required.");

        if (items.Count == 0)
            throw new DomainException("Order must contain at least one item.");

        var order = new Order
        {
            Id = Guid.NewGuid(),
            CustomerId = customerId,
            Status = OrderStatus.Draft,
            TotalAmount = Money.Sum(items.Select(i => i.LineTotal))
        };

        order._items.AddRange(items);
        return order;
    }

    public void Confirm()
    {
        if (Status != OrderStatus.Draft)
            throw new DomainException($"Cannot confirm order in {Status} status.");
        Status = OrderStatus.Confirmed;
    }

    public void Cancel()
    {
        if (Status == OrderStatus.Shipped)
            throw new DomainException("Cannot cancel a shipped order.");
        Status = OrderStatus.Cancelled;
    }
}

// ── Guarantees ────────────────────────────────────────────────────────
// 1. No framework using directives — the entity compiles against
//    System.Runtime only. No EF Core, no ASP.NET, no JSON library.
// 2. Money value object — currency consistency enforced at the type
//    level. Money.Sum() validates currency agreement internally.
// 3. private set on all properties — state can only change through
//    entity methods that enforce invariants.
// 4. Factory method Create() — encapsulates construction validation.
//    The only way to create an Order is through a path that checks
//    business rules.
// 5. Behavior on the entity — Confirm() and Cancel() enforce state
//    transitions. Business rules live WHERE THE DATA LIVES.
```

The architectural consequence of Approach A is structural and cumulative. Every `[Key]` attribute ties the domain to EF Core. Every `[JsonIgnore]` attribute ties the domain to ASP.NET Core's serialization. Every `decimal` primitive ties the domain to runtime validation that should be compile-time enforcement. Switching from EF Core to Dapper requires modifying the entity. Switching from REST to gRPC requires modifying the entity. The domain layer — the most valuable code in the system — becomes the layer that must change when infrastructure changes. This is the exact inversion of the Dependency Rule: the innermost layer depends on outer layers.

Approach B eliminates these coupling points through three mechanisms. First, the entity has no framework references: the `.csproj` for the Domain project contains no NuGet package references and no project references to Infrastructure. Second, the entity uses value objects (`Money`, `OrderItem`) that encapsulate business rules at the type level, replacing runtime assertions with compile-time constraints. Third, the entity contains behavior (`Create`, `Confirm`, `Cancel`) that enforces business invariants directly, eliminating the need for external services to contain business logic.

## Operational Implications

### Anti-Corruption Layer (ACL)

When the domain integrates with external systems that have their own data models, the Anti-Corruption Layer prevents external model contamination. The ACL translates between external representations and domain representations, ensuring the domain speaks its own language and never adopts the terminology or structure of an external system.

In .NET, the ACL is an adapter class that wraps an external client and maps the external response to a domain entity. The adapter implements an outbound port interface defined by the domain. The domain never sees the external model directly. This pattern is critical when integrating with legacy systems whose schemas change frequently: without an ACL, external model changes ripple into the domain layer, creating a dependency that defeats the entire purpose of Clean Architecture.

The translation work inside an ACL is deliberately mechanical and explicit. It converts external identifiers, enums, date formats, and status codes into domain types, and it throws `DomainException` when an external value cannot be represented in the domain's vocabulary rather than silently coercing it. That explicitness is the point: every assumption about the external system is visible at the boundary, tested in the adapter, and never allowed to leak inward.

### Composition Over Inheritance

Modern .NET Clean Architecture favors composition over inheritance in the domain layer. Entities compose value objects (`Money`, `Address`, `OrderItem`) rather than inheriting from base classes. Domain services compose entities and value objects rather than extending entity hierarchies. Composition produces flat, testable, replaceable components. Inheritance produces deep, coupled, fragile hierarchies. Value objects in particular serve as compile-time enforcement of essential business rules: a `Money` type that encapsulates both amount and currency, with an overloaded `+` operator that validates currency consistency, prevents an entire class of business errors before the code runs.

### The Shared Kernel Pattern

In multi-team environments, multiple bounded contexts may share a small set of common types: value objects (`Money`, `Address`), base entity classes (`Entity<TId>`), and domain event infrastructure (`IDomainEvent`). These shared types are extracted into a `SharedKernel.csproj` project that both Domain projects reference. The Shared Kernel follows the same dependency rules as the Domain project: zero infrastructure dependencies, only .NET base libraries. Changes to the Shared Kernel require coordination across all dependent teams, which means the Shared Kernel must remain as small and stable as possible. A common mistake is expanding the Shared Kernel over time until the coordination cost exceeds the benefit of sharing.

### When Clean Architecture Is Worth the Investment

Clean Architecture imposes structural overhead that simple applications do not need. A CRUD API with four endpoints and a single database table does not benefit from four concentric circles, anti-corruption layers, and domain events.

The pattern becomes worth the investment when: the domain has complex business rules that change independently of infrastructure; the application will be maintained for years with multiple teams; the infrastructure may change (different database, different hosting, different transport); or the business rules must be tested extensively without infrastructure overhead.

The indicators are concrete and measurable. If unit tests require a database connection, the domain is coupled to infrastructure. If business rules are spread across controller actions, repository methods, and service classes without a clear domain model, the architecture is a big ball of mud. If changing a business rule requires modifying files in three or more layers, the layers are not properly separated. The decision framework is: fewer than three significant business invariants warrants layered architecture (Section 02). Complex invariants, multiple bounded contexts, or infrastructure that may change warrant Clean Architecture. The boundary is domain complexity and longevity expectation, not team size or application size.

## Comparison Table: Clean vs Hexagonal vs Layered

| Property | Clean Architecture | Hexagonal Architecture | Layered Architecture |
|---|---|---|---|
| **Dependency direction** | Inward toward domain ring | Inward toward core via ports | Downward toward data layer |
| **Domain knows about infrastructure** | No | No | Yes (knows about data access) |
| **Replaceability** | Infrastructure swappable per adapter | Infrastructure swappable per adapter | Infrastructure changes ripple upward |
| **Interface ownership** | Domain defines interfaces; infra implements | Core defines ports; adapters implement | Each layer defines its own interfaces |
| **Bidirectional ports** | Implicit (inbound use cases, outbound adapters) | Explicit (inbound + outbound ports) | Not applicable |
| **Testability of domain** | Unit tests without any infrastructure | Unit tests without any infrastructure | Often requires database or mocks |
| **Project count overhead** | 4+ projects (Domain, Application, Infrastructure, Presentation) | 3+ projects (Core, Ports, Adapters) | 3 projects (Presentation, Business, Data) |
| **When to use** | Complex domain, multi-year maintenance, infrastructure may change | Same as Clean; preferred when bidirectional port clarity matters | Simple CRUD, few invariants, short lifecycle |
| **Primary risk** | Over-engineering simple domains | Vocabulary confusion with Clean | Boundary erosion without enforcement |

## Transition to Section 04

Clean Architecture and Hexagonal Architecture depend on one principle more than any other: each module handles one concern and does not reach into another module's domain. The Concentric rings and port-adapter boundaries are structural expressions of this principle — but the principle itself operates at a lower level of abstraction, at the boundary between individual modules, classes, and responsibilities. Section 04 examines how separation of concerns operates at the module level in .NET, how feature-based folder structures enforce separation more effectively than layer-based structures, and how vertical slice architecture reorganizes applications around operations rather than technical layers.
